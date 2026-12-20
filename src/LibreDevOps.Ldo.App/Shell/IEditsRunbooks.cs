namespace LibreDevOps.Ldo.App.Shell;

/// <summary>The page where the person's own runbooks are edited, copied and deleted: the rail's menu sends them there.</summary>
public interface IEditsRunbooks
{
    /// <summary>Opens one of the person's own runbooks for editing, once any unsaved changes are dealt with.</summary>
    /// <param name="pageId">The id of the runbook's page.</param>
    /// <param name="askDelete">Whether to ask straight away to delete it.</param>
    /// <returns>Whether it is one of the person's own runbooks.</returns>
    bool Edit(string pageId, bool askDelete);

    /// <summary>Opens a copy of one of the person's own runbooks, not saved, under a new name, once any unsaved changes are dealt with.</summary>
    /// <param name="pageId">The id of the runbook's page.</param>
    /// <returns>Whether it is one of the person's own runbooks.</returns>
    bool Copy(string pageId);
}
