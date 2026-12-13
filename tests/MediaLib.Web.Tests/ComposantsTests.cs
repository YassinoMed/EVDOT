namespace MediaLib.Web.Tests;

using Bunit;
using MediaLib.Web.Client.Components;
using Shouldly;
using Xunit;

public sealed class ComposantsTests
{
    [Fact]
    public void ConfirmationModalFermeNaffichePasLaBoite()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;

        var composant = contexte.Render<ConfirmationModal>(parametres => parametres
            .Add(p => p.IsOpen, false)
            .Add(p => p.Title, "Supprimer ?")
            .Add(p => p.Message, "Action irréversible.")
            .Add(p => p.ConfirmLabel, "Supprimer")
            .Add(p => p.OnConfirm, () => { })
            .Add(p => p.OnCancel, () => { }));

        composant.Markup.ShouldNotContain("Supprimer ?");
    }

    [Fact]
    public void ConfirmationModalOuverteExposeLeTitreEtLEspaceContexte()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;

        var composant = contexte.Render<ConfirmationModal>(parametres => parametres
            .Add(p => p.IsOpen, true)
            .Add(p => p.Title, "Désactiver ce compte ?")
            .Add(p => p.Message, "Le compte ne pourra plus se connecter.")
            .Add(p => p.ConfirmLabel, "Désactiver")
            .Add(p => p.OnConfirm, () => { })
            .Add(p => p.OnCancel, () => { }));

        composant.Markup.ShouldContain("Désactiver ce compte ?");
        composant.Markup.ShouldContain("dialog", Case.Insensitive);
    }

    [Fact]
    public void ConfirmationModalAccepteCancelLabelPersonnalise()
    {
        using var contexte = new BunitContext();
        contexte.JSInterop.Mode = JSRuntimeMode.Loose;

        var composant = contexte.Render<ConfirmationModal>(parametres => parametres
            .Add(p => p.IsOpen, true)
            .Add(p => p.Title, "Supprimer ?")
            .Add(p => p.Message, "Action irréversible.")
            .Add(p => p.ConfirmLabel, "Supprimer")
            .Add(p => p.CancelLabel, "Conserver")
            .Add(p => p.OnConfirm, () => { })
            .Add(p => p.OnCancel, () => { }));

        composant.Markup.ShouldContain("Conserver");
    }
}
