namespace LibreDevOps.Ldo.Core.Http;

/// <summary>Gives what sends a request over the network. Holding one loads nothing of the network stack.</summary>
public interface ITransportSource
{
    /// <summary>Gives the sender, making it the first time.</summary>
    /// <returns>The sender.</returns>
    HttpMessageInvoker GetInvoker();
}
