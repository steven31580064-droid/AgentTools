using System;
using AgentTools.UI;
using Xunit;

namespace AgentTools.Tests;

public sealed class CodexWebViewHostAttachmentTrackerTests
{
    [Fact]
    public void FirstAttachmentAndSameHostReuseExistingWindowedControl()
    {
        var tracker = new CodexWebViewHostAttachmentTracker();

        var first = tracker.Observe(new IntPtr(10), new IntPtr(20), CodexOfficialWebViewHostingMode.Windowed);
        var second = tracker.Observe(new IntPtr(10), new IntPtr(20), CodexOfficialWebViewHostingMode.Windowed);

        Assert.Equal(CodexWebViewHostAttachmentAction.FirstAttachment, first.Action);
        Assert.Equal(CodexWebViewHostAttachmentAction.Reuse, second.Action);
    }

    [Fact]
    public void RootOrNativeHostChangeRecreatesWindowedControl()
    {
        var rootTracker = new CodexWebViewHostAttachmentTracker();
        rootTracker.Observe(new IntPtr(10), new IntPtr(20), CodexOfficialWebViewHostingMode.Windowed);
        var changedRoot = rootTracker.Observe(new IntPtr(11), new IntPtr(20), CodexOfficialWebViewHostingMode.Windowed);

        var nativeTracker = new CodexWebViewHostAttachmentTracker();
        nativeTracker.Observe(new IntPtr(10), new IntPtr(20), CodexOfficialWebViewHostingMode.Windowed);
        var changedNative = nativeTracker.Observe(new IntPtr(10), new IntPtr(21), CodexOfficialWebViewHostingMode.Windowed);

        Assert.Equal(CodexWebViewHostAttachmentAction.RecreateControl, changedRoot.Action);
        Assert.Equal(CodexWebViewHostAttachmentAction.RecreateControl, changedNative.Action);
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(11, true)]
    public void CompositionControlRecreatesOnlyWhenReattachedToADifferentRoot(int newRoot, bool shouldRecreate)
    {
        var tracker = new CodexWebViewHostAttachmentTracker();
        tracker.Observe(new IntPtr(10), IntPtr.Zero, CodexOfficialWebViewHostingMode.Composition);

        var detached = tracker.Observe(IntPtr.Zero, IntPtr.Zero, CodexOfficialWebViewHostingMode.Composition);
        var changed = tracker.Observe(new IntPtr(newRoot), IntPtr.Zero, CodexOfficialWebViewHostingMode.Composition);

        Assert.Equal(CodexWebViewHostAttachmentAction.MissingHost, detached.Action);
        Assert.Equal(
            shouldRecreate ? CodexWebViewHostAttachmentAction.RecreateControl : CodexWebViewHostAttachmentAction.Reuse,
            changed.Action);
    }

    [Fact]
    public void MissingPresentationSourceDefersInitializationDecision()
    {
        var tracker = new CodexWebViewHostAttachmentTracker();

        var observation = tracker.Observe(IntPtr.Zero, IntPtr.Zero, CodexOfficialWebViewHostingMode.Windowed);

        Assert.Equal(CodexWebViewHostAttachmentAction.MissingHost, observation.Action);
    }
}
