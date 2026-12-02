using Microsoft.AspNetCore.Components;
using QaqcForms.Services;

namespace QaqcForms.Components;

/// <summary>Base de todos los componentes: expone <c>L</c> (traducciones) y se vuelve a pintar al cambiar el idioma.</summary>
public abstract class LocComponent : ComponentBase, IDisposable
{
    [Inject] protected Loc L { get; set; } = default!;

    protected override void OnInitialized() => L.Changed += Rerender;

    void Rerender() => InvokeAsync(StateHasChanged);

    public virtual void Dispose() => L.Changed -= Rerender;
}
