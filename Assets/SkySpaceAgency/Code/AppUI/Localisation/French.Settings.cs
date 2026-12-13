namespace SkySpaceAgency.AppUI.Localisation
{
    static partial class FrenchTable
    {
        // Settings tab, About included.
        static void Settings(Add t)
        {
            // Vessel situations of the header
            t("Pre launch", "Avant le lancement");
            t("Landed", "Posé");
            t("Splashed", "Amerri");
            t("Flying", "En vol");
            t("Sub orbital", "Suborbital");
            t("Orbiting", "En orbite");
            t("Escaping", "En évasion");

            t("Categories", "Catégories");
            t("General", "Général");
            t("Interface", "Interface");
            t("Staging", "Étages");
            t("Warp", "Warp");
            t("Logs", "Journaux");
            t("About", "À propos");
            t("About {0}", "À propos de {0}");
            t("Reset all?", "Tout remettre ?");
            t("Changes apply at once; pilots read them at their next phase",
              "Les changements s'appliquent tout de suite ; les pilotes les lisent à leur prochaine phase");
            t("Open the window", "Ouvrir la fenêtre");
            t("Opens and closes this window in flight and on the map. Rebind it in Redux's mod settings (this mod's Space Warp configuration, section Keybinds). The app bar button opens it too.",
              "Ouvre et ferme cette fenêtre en vol et sur la carte. La touche se change dans les réglages de mods de Redux (configuration Space Warp de ce mod, section Keybinds). Le bouton de la barre d'applications l'ouvre aussi.");
            t("Shortcut", "Raccourci");
            t("the default shortcut", "le raccourci par défaut");
            t("Compact flight bar while a pilot runs", "Barre de vol compacte quand un pilote vole");
            t("While a pilot flies and this window is closed, a small bar shows its phase, its readouts and a Stop button.",
              "Quand un pilote vole et que la fenêtre est fermée, une petite barre affiche sa phase, ses valeurs et un bouton Arrêter.");
            t("Interface scale", "Échelle de l'interface");
            t("Multiplies the game's UI Scale, for this window and the compact flight bar.",
              "Multiplie l'échelle d'interface du jeu, pour cette fenêtre et la barre de vol compacte.");
            t("Small window", "Petite fenêtre");
            t("Scale", "Réduire");
            t("Reflow", "Réorganiser");
            t("When the window is smaller than the layout of the mockups: Scale keeps the three columns, the timeline and the action bar and shrinks everything to fit, with no scrolling (down to half size); Reflow re-flows the columns (the view goes under the plan and the telemetry below 1100 px wide) and the page scrolls.",
              "Quand la fenêtre est plus petite que la mise en page prévue : « Réduire » garde les trois colonnes, la frise et la barre d'actions et rétrécit le tout pour que ça tienne, sans défilement (jusqu'à la moitié) ; « Réorganiser » replace les colonnes (la vue passe sous le plan et la télémétrie sous 1100 px de large) et la page défile.");
            t("Auto staging", "Étagement automatique");
            t("Fires the next stage as soon as a lit engine runs out of propellant (the classic window's title bar toggle). A landing with a chosen stage suspends it and drops its stages itself.",
              "Déclenche l'étage suivant dès qu'un moteur allumé n'a plus d'ergols. Un atterrissage avec un étage choisi le suspend et largue lui-même ses étages.");
            t("Freeze the pilots after staging", "Figer les pilotes après un étagement");
            t("Staging counts as in progress this long (game seconds) after each stage, and the pilots wait for it.",
              "Après chaque étage, l'étagement compte comme en cours pendant ce temps (secondes de jeu) et les pilotes attendent.");
            t("Warp during burns", "Warp pendant les poussées");
            t("Used by every closed-loop burn (Node, Orbit, Transfer, Rendezvous). Also in NODES > ADVANCED.",
              "Utilisé par toutes les poussées en boucle fermée (nœud, orbite, transfert, rendez-vous). Aussi dans NŒUDS > AVANCÉ.");
            t("Now: {0}.", "Actuel : {0}.");
            t("Off (1x)", "Non (x1)");
            t("Physics (x4)", "Physique (x4)");
            t("Physics x4", "Physique x4");
            t("Rails (native)", "Rails (natif)");
            t("off (1x for the whole burn)", "désactivé (x1 pendant toute la poussée)");
            t("physics (up to x4)", "physique (jusqu'à x4)");
            t("rails (native warp for the middle of the burn, 1x at both ends)", "rails (warp natif au milieu de la poussée, x1 aux deux bouts)");
            t("Debug mode", "Mode débogage");
            t("Turns on the pilots kept for debugging and the pilots' extra diagnostics (more lines in the game's Player.log, debug readouts). The pilots' usual log lines are always written.",
              "Active les pilotes gardés pour le débogage et leurs diagnostics en plus (plus de lignes dans le Player.log du jeu, valeurs de débogage). Les lignes de journal habituelles sont toujours écrites.");
            t("Stage bridge: allow the calls", "Pont des étages : autoriser les appels");
            t("Work in progress for the booster return. Off: nothing calls Redux's stage recovery. The button below only reads Redux's state and the mod's own state and writes them to Player.log ([StageBridge] lines).",
              "Travail en cours pour le retour du booster. Désactivé : rien n'appelle la récupération d'étages de Redux. Le bouton ci-dessous lit seulement l'état de Redux et du mod et l'écrit dans Player.log (lignes [StageBridge]).");
            t("Stage bridge: log state", "Pont des étages : journaliser");
            t("CREDITS", "CRÉDITS");
            t("THANKS", "REMERCIEMENTS");
            t("{0}: every change stays under the same licence, and the credits above are never removed. Reset (bottom right, click twice) puts every setting of the mod back to its default, the Landing profiles included.",
              "{0} : chaque changement reste sous la même licence, et les crédits ci-dessus ne sont jamais retirés. Réinitialiser (en bas à droite, deux clics) remet tous les réglages du mod par défaut, profils d'atterrissage compris.");
            t("{0}. Based on K2-D2, the droid astropilot.", "{0}. Basé sur K2-D2, le droïde astropilote.");
            t("Built on K2-D2 by Christophe Floutier", "Construit sur K2-D2 de Christophe Floutier");
            t("and its Redux port by IanMealworm", "et son portage Redux par IanMealworm");
            t("All credits: About", "Tous les crédits : À propos");
            t("Landing settings are saved per profile (vacuum / atmosphere)", "Les réglages d'atterrissage sont gardés par profil (vide / atmosphère)");
            t("version {0}", "version {0}");
            t("development build · editor", "version de développement · éditeur");
            t("Click Reset again to put every setting back to its default (Landing profiles included)",
              "Cliquez encore sur Réinitialiser pour remettre tous les réglages par défaut (profils d'atterrissage compris)");
            t("Every setting is back to its default", "Tous les réglages sont revenus par défaut");

            // Credits
            t("the original K2-D2 mod, the droid astropilot, for SpaceWarp1", "le mod K2-D2 d'origine, le droïde astropilote, pour SpaceWarp1");
            t("the Redux port (K2D2Redux), the base of this remix, and K2-D2 1.4.0 / 1.4.1 ported here",
              "le portage Redux (K2D2Redux), base de ce remix, et K2-D2 1.4.0 / 1.4.1 repris ici");
            t("the much smaller download (K2D2Redux PR #2) and the window drag fixes (K2-D2 1.4.x)",
              "le téléchargement bien plus léger (K2D2Redux PR n° 2) et les correctifs du déplacement de fenêtre (K2-D2 1.4.x)");
            t("the initial Redux port, re-targeted at Redux's API", "le premier portage Redux, réécrit sur l'API de Redux");
            t("the original Circularize work", "le travail d'origine sur la circularisation");
            t("original testing and code help, especially node creation; author of Flight Plan",
              "premiers tests et aide au code, surtout la création de nœuds ; auteur de Flight Plan");
            t("named the mod", "a donné son nom au mod");
            t("SpaceWarp and AutoBurn, which the original mod was built on", "SpaceWarp et AutoBurn, sur lesquels le mod d'origine reposait");
            t("LazyOrbit, which the original mod's first steps were based on", "LazyOrbit, base des premiers pas du mod d'origine");
            t("the Redux modding framework and the Redux.Template project scaffold", "le cadre de modding Redux et le modèle de projet Redux.Template");
            t("Thanks to <b>KSP2 Modding Society</b> for the huge help and support.", "Merci à la <b>KSP2 Modding Society</b> pour son aide et son soutien énormes.");
            t("Especially <b>@Munix</b> for the UITK for KSP2 mod and It's great project template.",
              "En particulier <b>@Munix</b> pour le mod UITK for KSP2 et son excellent modèle de projet.");
            t("<b>@schlosrat</b> for the Flight Plan Mod and for the communicative enthusiasm.",
              "<b>@schlosrat</b> pour le mod Flight Plan et son enthousiasme communicatif.");
            t("<b>@DunaColonist</b> for it's HUD display that help me a lot for debugging dock pilot.",
              "<b>@DunaColonist</b> pour son affichage HUD, très utile pour déboguer le pilote d'amarrage.");
            t("and <b>@Cheese</b> of course for creating the Modding society itself.",
              "et <b>@Cheese</b>, bien sûr, pour avoir créé la Modding Society.");
        }
    }
}
