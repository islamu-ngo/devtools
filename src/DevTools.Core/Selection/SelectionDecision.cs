namespace DevTools.Core.Selection;

public closed record class SelectionDecision
{
    private protected SelectionDecision(SelectionOptions options) => Options = options;

    public SelectionOptions Options { get; }
}
