using System.Windows.Controls;

namespace LibreDevOps.Ldo.Desktop.Detections;

/// <summary>The Detections page: the tenant's custom detection rules, each with its query and as YAML for Terraform.</summary>
public sealed partial class DetectionsView : UserControl
{
    /// <summary>Makes the view.</summary>
    public DetectionsView() => InitializeComponent();
}
