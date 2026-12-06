using Scoresheets.Core.Localization;
using Microsoft.AspNetCore.Components;

namespace Scoresheets.UI.Components;

/// <summary>Base for every page/component with text: re-renders when the language changes.</summary>
public abstract class LocalizedComponent : ComponentBase, IDisposable
{
    [Inject] protected Localizer L { get; set; } = default!;

    protected override void OnInitialized() => L.Changed += OnLanguageChanged;

    private void OnLanguageChanged() => InvokeAsync(StateHasChanged);

    public virtual void Dispose()
    {
        L.Changed -= OnLanguageChanged;
        GC.SuppressFinalize(this);
    }
}
