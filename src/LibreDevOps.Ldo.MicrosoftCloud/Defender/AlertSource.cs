namespace LibreDevOps.Ldo.MicrosoftCloud.Defender;

/// <summary>Which services an alerts check reads alerts from.</summary>
public enum AlertSource
{
    /// <summary>Defender for Endpoint alone, through its own API: the default.</summary>
    Endpoint,

    /// <summary>
    /// Every service Defender XDR gathers alerts from (Defender for Endpoint, Office 365, Identity,
    /// Cloud Apps, Entra ID Protection and the rest), through Graph's security API.
    /// </summary>
    All,
}
