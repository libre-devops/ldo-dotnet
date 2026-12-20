using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using LibreDevOps.Ldo.Desktop.Markup;
using LibreDevOps.Ldo.Desktop.Tests.Harness;

namespace LibreDevOps.Ldo.Desktop.Tests.Markup;

// Motion is off in every other test and in the pictures: a test that turns it on turns it off again.
// Nothing here waits for a movement to end (that would take a real clock): each checks what is
// started, and that the property's own value is already the final one.
[TestClass]
public sealed class MotionTests
{
    [TestMethod]
    public void While_motion_is_off_an_eased_opacity_is_set_at_once() => UiThreadHost.Run(() =>
    {
        Border overlay = new();
        Motion.SetOpacity(overlay, 0);
        Assert.AreEqual(0, overlay.Opacity);

        Motion.SetOpacity(overlay, 1);

        Assert.AreEqual((1.0, 1.0), (Motion.GetOpacity(overlay), overlay.Opacity));
        Assert.IsFalse(overlay.HasAnimatedProperties);
    });

    [TestMethod]
    public void While_motion_is_on_an_eased_opacity_moves_to_its_new_value_and_back_from_part_way() => On(() =>
    {
        Border overlay = new();
        Motion.SetOpacity(overlay, 0);
        Assert.IsFalse(overlay.HasAnimatedProperties, "The first value an element is given is where it starts.");

        Motion.SetOpacity(overlay, 1);
        Assert.IsTrue(overlay.HasAnimatedProperties);
        Assert.AreEqual(1.0, (double)overlay.GetAnimationBaseValue(UIElement.OpacityProperty), "Its own value is the final one.");

        Motion.SetOpacity(overlay, 0);
        Assert.IsTrue(overlay.HasAnimatedProperties);
        Assert.AreEqual(0.0, (double)overlay.GetAnimationBaseValue(UIElement.OpacityProperty));
    });

    [TestMethod]
    public void Motion_turned_off_part_way_leaves_the_final_value_at_once() => On(() =>
    {
        Border overlay = new();
        Motion.SetOpacity(overlay, 0);
        Motion.SetOpacity(overlay, 1);

        Motion.IsOn = false;
        Motion.SetOpacity(overlay, 0);

        Assert.AreEqual(0, overlay.Opacity);
        Assert.IsFalse(overlay.HasAnimatedProperties);
    });

    [TestMethod]
    public void While_motion_is_off_a_change_of_page_is_drawn_at_once() => UiThreadHost.Run(() =>
    {
        ContentControl page = new();
        Motion.SetRise(page, 6);
        Motion.SetEnterOn(page, "hunting");

        Motion.SetEnterOn(page, "pim");

        Assert.IsFalse(page.HasAnimatedProperties);
        Assert.AreSame(Transform.Identity, page.RenderTransform);
        Assert.AreEqual("pim", Motion.GetEnterOn(page));
    });

    [TestMethod]
    public void While_motion_is_on_a_change_of_page_fades_it_in_rising_into_place_but_not_the_first() => On(() =>
    {
        ContentControl page = new();
        Motion.SetRise(page, 6);

        Motion.SetEnterOn(page, "hunting");
        Assert.IsFalse(page.HasAnimatedProperties, "The first page is there as the view opens.");

        Motion.SetEnterOn(page, "pim");
        TranslateTransform shift = (TranslateTransform)page.RenderTransform;
        Assert.IsTrue(page.HasAnimatedProperties);
        Assert.IsTrue(shift.HasAnimatedProperties);
        Assert.AreEqual(1.0, (double)page.GetAnimationBaseValue(UIElement.OpacityProperty));
        Assert.AreEqual(0.0, (double)shift.GetAnimationBaseValue(TranslateTransform.YProperty));
        Assert.AreEqual(6, Motion.GetRise(page));
    });

    [TestMethod]
    public void An_element_with_a_transform_of_its_own_keeps_it_and_only_fades_in() => On(() =>
    {
        ScaleTransform own = new(2, 2);
        Border card = new() { RenderTransform = own };
        Motion.SetRise(card, 6);

        Motion.Enter(card);

        Assert.AreSame(own, card.RenderTransform);
        Assert.IsFalse(own.HasAnimatedProperties);
        Assert.IsTrue(card.HasAnimatedProperties);
    });

    [TestMethod]
    public void A_panel_with_no_rise_only_fades_in() => On(() =>
    {
        Border panel = new();
        Motion.SetAppear(panel, true);
        Assert.IsTrue(Motion.GetAppear(panel));

        Motion.Enter(panel);

        Assert.IsTrue(panel.HasAnimatedProperties);
        Assert.AreSame(Transform.Identity, panel.RenderTransform);
    });

    [TestMethod]
    public void A_dot_breathes_only_while_motion_is_on_and_something_is_under_way() => UiThreadHost.Run(() =>
    {
        Ellipse dot = new();
        Motion.SetPulse(dot, true);
        Assert.IsFalse(dot.HasAnimatedProperties, "Motion is off.");
        Motion.SetPulse(dot, false);

        Motion.IsOn = true;
        try
        {
            Motion.SetPulse(dot, true);
            Assert.IsTrue(dot.HasAnimatedProperties);
            Assert.IsTrue(Motion.GetPulse(dot));

            Motion.SetPulse(dot, false);
            Assert.IsFalse(dot.HasAnimatedProperties);
            Assert.AreEqual(1, dot.Opacity);
        }
        finally
        {
            Motion.IsOn = false;
        }
    });

    [TestMethod]
    public void Windows_animation_effects_turned_off_or_a_remote_session_keep_everything_still()
    {
        Assert.IsTrue(Motion.Allowed(windowsAnimates: true, remoteSession: false));
        Assert.IsFalse(Motion.Allowed(windowsAnimates: false, remoteSession: false));
        Assert.IsFalse(Motion.Allowed(windowsAnimates: true, remoteSession: true));
        Assert.IsFalse(Motion.Allowed(windowsAnimates: false, remoteSession: true));
    }

    [TestMethod]
    public void It_needs_an_element()
    {
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Motion.GetOpacity(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Motion.SetOpacity(null!, 1));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Motion.GetEnterOn(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Motion.SetEnterOn(null!, "pim"));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Motion.GetAppear(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Motion.SetAppear(null!, true));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Motion.GetRise(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Motion.SetRise(null!, 6));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Motion.GetPulse(null!));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Motion.SetPulse(null!, true));
        _ = Assert.ThrowsExactly<ArgumentNullException>(() => Motion.Enter(null!));
    }

    private static void On(Action body) => UiThreadHost.Run(() =>
    {
        Motion.IsOn = true;
        try
        {
            body();
        }
        finally
        {
            Motion.IsOn = false;
        }
    });
}
