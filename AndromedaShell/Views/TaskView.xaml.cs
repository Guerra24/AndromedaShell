using AndromedaShell.Models;
using AndromedaShell.Services;
using AndromedaShell.ViewModels;
using CommunityToolkit.WinUI;
using CommunityToolkit.WinUI.Animations;
using MobileShell.Extensions;
using TerraFX.Interop.Windows;
using Windows.Foundation;
using Windows.UI.Composition;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Hosting;
using Windows.UI.Xaml.Media.Animation;
using WindowsUdk.UI.Shell;
using XamlHostingKit;
using static TerraFX.Interop.Windows.Windows;

namespace AndromedaShell.Views;

public sealed partial class TaskView : Grid
{

    private static AnimationBuilder FadeInDesktop = AnimationBuilder.Create().Opacity(to: 1, duration: TimeSpan.FromMilliseconds(120), easingMode: EasingMode.EaseIn);
    private static AnimationBuilder FadeOutDesktop = AnimationBuilder.Create().Opacity(to: 0, duration: TimeSpan.FromMilliseconds(120), easingMode: EasingMode.EaseIn);
    private static AnimationBuilder FadeIn = AnimationBuilder.Create().Opacity(to: 1, duration: TimeSpan.FromMilliseconds(400), easingMode: EasingMode.EaseIn);
    private static AnimationBuilder FadeOut = AnimationBuilder.Create().Opacity(to: 0, duration: TimeSpan.FromMilliseconds(400), easingMode: EasingMode.EaseOut);

    private DisplayMonitorInfo monitor;
    private XamlWindow window;

    private WindowThumbnail? desktop;

    public TaskViewViewModel Data { get; private set; }

    public TaskView(DisplayMonitorInfo monitor)
    {
        this.InitializeComponent();
        this.monitor = monitor;
        window = XamlWindow.Current;

        Service.TaskView[monitor.MonitorId] = Data = Service.TaskViewViewModel;

        Data.ShowTaskView += ShowTaskView;
        Data.HideTaskView += HideTaskView;

        window.SafeShutdown(Dispose);
    }

    private void Dispose()
    {
        desktop?.Dispose();
    }

    private async Task ShowTaskView()
    {
        ElementCompositionPreview.GetElementVisual(Apps).Opacity = 0;

        desktop?.Dispose();

        var area = monitor.DisplayArea;
        var work = monitor.MonitorWorkRect();
        var workUnscaled = monitor.WorkArea;

        SetWindowPos((HWND)window.WindowHandle.Value, HWND.HWND_TOPMOST, (int)workUnscaled.X, (int)workUnscaled.Y, 0, 0, SWP.SWP_NOSIZE | SWP.SWP_NOACTIVATE);
        window.Resize((float)work.Width, (float)work.Height);

        desktop = WindowThumbnailGenerator.GetDesktopBackgroundThumbnail(window.WindowHandle, window.Compositor, area.Width, area.Height);

        var virtualLeft = GetSystemMetrics(SM.SM_XVIRTUALSCREEN) / monitor.RawPixelsPerViewPixel;
        var virtualTop = GetSystemMetrics(SM.SM_YVIRTUALSCREEN) / monitor.RawPixelsPerViewPixel;
        var scale = 1.0f / (float)monitor.RawPixelsPerViewPixel;

        desktop.Visual.Offset = new((float)(virtualLeft - work.Left), (float)(virtualTop - work.Top), 0);
        desktop.Visual.Scale = new(scale, scale, 1.0f);

        ElementCompositionPreview.GetElementVisual(Desktop).Opacity = 0.0f;

        ElementCompositionPreview.SetElementChildVisual(Desktop, desktop.Visual);

        var app = Data.AppList.FirstOrDefault(app => monitor.MonitorId == MonitorFromWindow(app.Handle, MONITOR.MONITOR_DEFAULTTONULL) && !IsIconic(app.Handle));

        if (app != null)
        {
            Apps.UpdateLayout();

            var targetElement = Apps.ContainerFromItem(app)?.FindDescendant("Preview");

            if (targetElement != null)
            {
                var factory = new UndockedDevKit.Wrapper.WindowThumbnailFactory(app.WindowId);

                var scaledSource = new Size(factory.SourceSize.Width / monitor.RawPixelsPerViewPixel, factory.SourceSize.Height / monitor.RawPixelsPerViewPixel);

                using var thumbnail = factory.CreateVisual(window.Compositor, scaledSource);

                var relativeX = factory.SourceBounds.X / monitor.RawPixelsPerViewPixel - window.Bounds.X;
                var relativeY = factory.SourceBounds.Y / monitor.RawPixelsPerViewPixel - window.Bounds.Y;

                thumbnail.Visual.Offset = new((float)relativeX, (float)relativeY, 0.0f);

                ElementCompositionPreview.SetElementChildVisual(Foreground, thumbnail.Visual);

                await Task.Delay(5);

                window.Show();

                await FadeInDesktop.StartAsync(Desktop);

                FadeIn.Start(Apps);

                var targetVisual = ElementCompositionPreview.GetElementVisual(targetElement);

                var targetPoint = targetElement.TransformToVisual(this).TransformPoint(new(0, 0));

                float scaleX = (float)(targetElement.ActualWidth / scaledSource.Width);
                float scaleY = (float)(targetElement.ActualHeight / scaledSource.Height);

                var easing = window.Compositor.CreateCubicBezierEasingFunction(new(0.00f, 0.4f), new(0.2f, 1.0f));
                var duration = TimeSpan.FromMilliseconds(400);

                var scaleAnim = window.Compositor.CreateVector3KeyFrameAnimation();
                scaleAnim.InsertKeyFrame(1.0f, new(scaleX, scaleY, 1.0f), easing);
                scaleAnim.Duration = duration;

                var offsetAnim = window.Compositor.CreateVector3KeyFrameAnimation();
                offsetAnim.InsertKeyFrame(1.0f, new((float)targetPoint.X, (float)targetPoint.Y, 0.0f), easing);
                offsetAnim.Duration = duration;

                var snapEase = window.Compositor.CreateStepEasingFunction();
                snapEase.StepCount = 1;
                snapEase.IsFinalStepSingleFrame = true;

                var opacityAnim = window.Compositor.CreateScalarKeyFrameAnimation();
                opacityAnim.InsertKeyFrame(0.0f, 0.0f);
                opacityAnim.InsertKeyFrame(1.0f, 1.0f, snapEase);
                opacityAnim.Duration = duration;

                var animationGroup = window.Compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
                thumbnail.Visual.StartAnimation("Scale", scaleAnim);
                thumbnail.Visual.StartAnimation("Offset", offsetAnim);
                targetVisual.StartAnimation("Opacity", opacityAnim);

                var tcs = new TaskCompletionSource();

                animationGroup.Completed += (s, e) => tcs.SetResult();
                animationGroup.End();

                await tcs.Task;

                ElementCompositionPreview.SetElementChildVisual(Foreground, null);
                return;
            }
        }
        window.Show();
        await FadeInDesktop.StartAsync(Desktop);

        FadeIn.Start(Apps);
    }

    private async Task HideTaskView(TaskViewAppEntry? app)
    {
        var task = FadeOut.StartAsync(Apps);

        UndockedDevKit.Wrapper.DuplicateVisual? thumbnail = null;

        if (app != null)
        {
            var sourceElement = Apps.ContainerFromItem(app)?.FindDescendant("Preview");

            if (sourceElement != null)
            {
                var sourceVisual = ElementCompositionPreview.GetElementVisual(sourceElement);

                var factory = new UndockedDevKit.Wrapper.WindowThumbnailFactory(app.WindowId);

                var scaledSource = new Size(factory.SourceSize.Width / monitor.RawPixelsPerViewPixel, factory.SourceSize.Height / monitor.RawPixelsPerViewPixel);

                thumbnail = factory.CreateVisual(window.Compositor, scaledSource);

                var relativeX = factory.SourceBounds.X / monitor.RawPixelsPerViewPixel - window.Bounds.X;
                var relativeY = factory.SourceBounds.Y / monitor.RawPixelsPerViewPixel - window.Bounds.Y;

                var targetPoint = sourceElement.TransformToVisual(this).TransformPoint(new(0, 0));

                float scaleX = (float)(sourceElement.ActualWidth / scaledSource.Width);
                float scaleY = (float)(sourceElement.ActualHeight / scaledSource.Height);

                thumbnail.Visual.Scale = new(scaleX, scaleY, 1.0f);
                thumbnail.Visual.Offset = new((float)targetPoint.X, (float)targetPoint.Y, 0.0f);

                ElementCompositionPreview.SetElementChildVisual(Foreground, thumbnail.Visual);

                await Task.Delay(5);

                var easing = window.Compositor.CreateCubicBezierEasingFunction(new(0.00f, 0.4f), new(0.2f, 1.0f));
                var duration = TimeSpan.FromMilliseconds(400);

                var scaleAnim = window.Compositor.CreateVector3KeyFrameAnimation();
                scaleAnim.InsertKeyFrame(1.0f, new(1.0f, 1.0f, 1.0f), easing);
                scaleAnim.Duration = duration;

                var offsetAnim = window.Compositor.CreateVector3KeyFrameAnimation();
                offsetAnim.InsertKeyFrame(1.0f, new((float)relativeX, (float)relativeY, 0.0f), easing);
                offsetAnim.Duration = duration;

                var opacityAnim = window.Compositor.CreateScalarKeyFrameAnimation();
                opacityAnim.InsertKeyFrame(0.0f, 0.0f);
                opacityAnim.InsertKeyFrame(1.0f, 0.0f);
                opacityAnim.Duration = duration;

                var animationGroup = window.Compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
                thumbnail.Visual.StartAnimation("Scale", scaleAnim);
                thumbnail.Visual.StartAnimation("Offset", offsetAnim);
                sourceVisual.StartAnimation("Opacity", opacityAnim);

                var tcs = new TaskCompletionSource();

                animationGroup.Completed += (s, e) => tcs.SetResult();
                animationGroup.End();

                await Task.WhenAll(tcs.Task, task);

                sourceVisual.Opacity = 1.0f;
            }
        }

        await task;

        await FadeOutDesktop.StartAsync(Desktop);

        window.Hide();
        thumbnail?.Dispose();
        ElementCompositionPreview.SetElementChildVisual(Foreground, null);
        ElementCompositionPreview.SetElementChildVisual(Desktop, null);
        desktop?.Dispose();
        desktop = null;
    }

}
