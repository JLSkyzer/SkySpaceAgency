namespace SkySpaceAgency.AppUI.Localisation
{
    static partial class FrenchTable
    {
        // The return plan of a launch and the early separation Lift flies.
        static void LiftReturn(Add t)
        {
            t("Recover", "Récupérer");
            t("Lower goal", "Objectif réduit");
            t("Expend", "Sacrifier");
            t("* Placeholders shared with the Return pilot, not computed: no entry burn (Land's heat guard decides) and Land's boost-back reserve for the landing. The ascent is predicted without air drag, with the {0} profile: the times are estimates, the real cut is decided in flight from the fuel left.",
              "* Valeurs forfaitaires partagées avec le pilote de retour, non calculées : pas de freinage de rentrée (la protection thermique d'Atterrir décide) et la réserve de boostback d'Atterrir pour l'atterrissage. La montée est simulée sans traînée, profil {0} : les heures sont des estimations, la vraie coupure est décidée en vol selon le carburant.");
            t("No booster to recover: no separation of this rocket drops an engine and keeps your control part and docking ports.",
              "Aucun booster à récupérer : aucune séparation de cette fusée ne largue un moteur en gardant la pièce de commande, les ports, les parachutes et les pieds.");
            t("Not checked yet. Check the plan before the launch, or Start does it.", "Pas encore vérifié. Vérifiez le plan avant le lancement, ou Démarrer le fera.");
            t("The settings changed since this check: check the plan again.", "Les réglages ont changé depuis la vérification : revérifiez le plan.");
            t("If they clash: separate early for the booster and fly the upper stage to the lower orbit the plan recommends.",
              "En cas de conflit : séparer tôt pour le booster et envoyer l'étage supérieur sur l'orbite plus basse proposée.");
            t("If they clash: fly as usual and give the booster up (no early separation).", "En cas de conflit : voler normalement et perdre le booster (pas de séparation anticipée).");
            t("If they clash: separate early for the booster even if the upper stage then falls short of the goal. The plan warns before the launch.",
              "En cas de conflit : séparer tôt pour le booster même si l'étage supérieur n'atteint pas l'objectif. Le plan prévient avant le lancement.");
            t("Auto ({0})", "Auto ({0})");
            t("separated by stage {0}", "séparé par l'étage {0}");
            t("drops {0} part", "largue {0} pièce");
            t("drops {0} parts", "largue {0} pièces");
            t("by stage {0}", "par l'étage {0}");
            t("firing stage {0}", "déclenchement de l'étage {0}");
            t("Separated by {0} (not checked)", "Séparé par : {0} (non vérifié)");
            t("Saved: {0} (no booster)", "Enregistré : {0} (pas un booster)");
            t("The saved choice ({0}) is no booster on this rocket: choose Auto.", "Le choix enregistré ({0}) n'est pas un booster sur cette fusée : choisissez Auto.");
            t("{0} Choose Auto once there is one.", "{0} Choisissez Auto quand il y en aura un.");
            t("The plan could not be shown ({0}).", "Le plan n'a pas pu être affiché ({0}).");
            t("no verdict", "pas de verdict");
            t("no early cut needed", "pas de coupure anticipée");
            t("Recoverable", "Récupérable");
            t("cut at {0}", "coupure à {0}");
            t("Recoverable, tight", "Récupérable, juste");
            t("Conflict: the booster and the goal clash", "Conflit : le booster et l'objectif se gênent");
            t("Not recoverable", "Non récupérable");
            t("Not checked", "Non vérifié");
            t("not checked", "non vérifié");
            t("Booster", "Booster");
            t("{0} part leaves", "{0} pièce part");
            t("{0} parts leave", "{0} pièces partent");
            t("{0} ({1} part leaves)", "{0} ({1} pièce part)");
            t("{0} ({1} parts leave)", "{0} ({1} pièces partent)");
            t("Separated by", "Séparé par");
            t("Expected separation", "Séparation prévue");
            t("{0}, ascent burn ends", "{0}, fin de la poussée de montée");
            t("Boostback", "Boostback");
            t("Entry burn", "Freinage de rentrée");
            t("Landing", "Atterrissage");
            t("Needed", "Nécessaire");
            t("Booster holds", "Le booster aura");
            t("Slack at the cut", "Surplus à la coupure");
            t("Upper stage", "Étage supérieur");
            t("OK, {0} m/s spare", "OK, {0} m/s de surplus");
            t("short by {0} m/s", "il manque {0} m/s");
            t("No lower goal was worked out.", "Aucun objectif réduit n'a été calculé.");
            t("Recommended lower goal: {0} (needs {1} m/s, the upper stage has {2} m/s).",
              "Objectif réduit conseillé : {0} (demande {1} m/s, l'étage supérieur en a {2}).");
            t("No lower goal fits: only expending the booster reaches a goal.", "Aucun objectif réduit ne convient : seul le sacrifice du booster atteint un objectif.");
            t("Your choice: expend the booster. Lift flies as usual, with no early separation.", "Votre choix : sacrifier le booster. Le décollage se fait normalement, sans séparation anticipée.");
            t("Your choice: recover and fly the lower goal. It applies to an Orbit launch only: Lift flies to the original goal and the upper stage falls {0} m/s short.",
              "Votre choix : récupérer et viser l'objectif réduit. Il ne vaut que pour un lancement vers une orbite : l'objectif d'origine est visé et il manquera {0} m/s à l'étage supérieur.");
            t("Your choice: recover the booster and fly the upper stage to {0} km instead of {1} km.",
              "Votre choix : récupérer le booster et envoyer l'étage supérieur à {0} km au lieu de {1} km.");
            t("Your choice: recover and fly the lower goal, but {0}. Lift flies to the original goal and the upper stage falls {1} m/s short.",
              "Votre choix : récupérer et viser l'objectif réduit, mais {0}. L'objectif d'origine est visé et il manquera {1} m/s à l'étage supérieur.");
            t("Your choice: recover the booster. The upper stage falls {0} m/s short of the original goal.",
              "Votre choix : récupérer le booster. Il manquera {0} m/s à l'étage supérieur pour l'objectif d'origine.");
            t("Return: not armed", "Retour : non armé");
            t("Nothing was armed: Lift flies as usual.", "Rien n'est armé : le décollage se fait normalement.");
            t("Return armed · measuring", "Retour armé · mesure");
            t("Return armed · margin {0} m/s", "Retour armé · marge {0} m/s");
            t("Margin if cut now", "Marge si coupé maintenant");
            t("Booster needs", "Il faut au booster");
            t("Expected cut", "Coupure prévue");
            t("Cut in about", "Coupure dans environ");
            t("Booster has if cut now", "Il lui reste si coupé maintenant");
            t("These are the booster alone, as if it were separated now: they fall while it burns, and it is cut when the margin is used up.", "Ces chiffres sont ceux du booster seul, comme s'il était séparé maintenant : ils baissent pendant qu'il brûle, et il est coupé quand la marge est épuisée.");
            t("Cutting the booster: throttle held at 0", "Coupure du booster : gaz maintenus à 0");
            t("Separating: checking the split", "Séparation : vérification");
            t("Separated: settling the upper stage", "Séparé : stabilisation de l'étage supérieur");
            t("Booster separated", "Booster séparé");
            t("Booster separated at T+{0}", "Booster séparé à T+{0}");
            t("Switch to the booster and press Return on the Return tab.", "Passez sur le booster et appuyez sur Démarrer dans l'onglet Retour.");
            t("Gave up: the booster is not recoverable in this flight", "Abandon : le booster n'est pas récupérable sur ce vol");
            t("Nothing was touched; Lift flies as usual.", "Rien n'a été touché ; le décollage continue normalement.");
            t("The cut was refused", "Coupure refusée");
            t("A guard said no; nothing was fired.", "Une sécurité a refusé ; rien n'a été déclenché.");
            t("The separation failed", "La séparation a échoué");
            t("Something went wrong during the cut.", "Un problème est survenu pendant la coupure.");
            t("The return plan was stopped", "Le plan de retour a été arrêté");
            t("Cut at", "Coupure à");
            t("Expected", "Prévu");
            t("Margin at the last read", "Dernière marge lue");
            t("From the Lift plan, predicted from the pad (nothing has flown yet): {0}the booster must hold {1} m/s with the margin and would hold {2} m/s. After the cut you switch to the booster yourself and press Return; the landing figure is a placeholder.",
              "D'après le plan de décollage, simulé depuis le sol (rien n'a encore volé) : {0}le booster doit garder {1} m/s avec la marge et en garderait {2}. Après la coupure, passez vous-même sur le booster et lancez le retour ; la valeur d'atterrissage est forfaitaire.");
            t("From the Lift plan for {0}, predicted from the pad (nothing has flown yet): {1}the booster must hold {2} m/s with the margin and would hold {3} m/s. After the cut you switch to the booster yourself and press Return; the landing figure is a placeholder.",
              "D'après le plan de décollage vers {0}, simulé depuis le sol (rien n'a encore volé) : {1}le booster doit garder {2} m/s avec la marge et en garderait {3}. Après la coupure, passez vous-même sur le booster et lancez le retour ; la valeur d'atterrissage est forfaitaire.");
            t("Lift would cut and separate about T+{0},", "le décollage couperait et séparerait vers T+{0},");
            t("not armed: {0}", "non armé : {0}");

            // Reasons of the lower goal
            t("the choice is not the lower goal", "le choix n'est pas l'objectif réduit");
            t("the plan found no conflict", "le plan n'a trouvé aucun conflit");
            t("the plan has no recommended lower goal", "le plan n'a pas d'objectif réduit à conseiller");
            t("the recommended goal is around another body, which Lift cannot fly to from here", "l'objectif conseillé est autour d'un autre corps, hors de portée d'ici");
            t("the recommended lower goal has no usable altitude", "l'objectif réduit conseillé n'a pas d'altitude utilisable");
            t("the recommended lower goal ({0} km) is not below the target ({1} km)", "l'objectif réduit ({0} km) n'est pas sous la cible ({1} km)");

            // Verdict of the plan
            t("Not checked: {0}.", "Non vérifié : {0}.");
            t("no reason given", "raison non donnée");
            t("no separation prediction", "pas de prédiction de séparation");
            t("The booster cannot come back: {0}.", "Le booster ne peut pas revenir : {0}.");
            t("The booster cannot come back: {0}", "Le booster ne peut pas revenir : {0}");
            t("the separation could not be predicted", "la séparation n'a pas pu être prédite");
            t("the plan could not be evaluated at the expected cut", "le plan n'a pas pu être évalué à la coupure prévue");
            t("it is short by {0} m/s when the ascent burn ends", "il lui manque {0} m/s à la fin de la poussée de montée");
            t("The booster is cut about {0} s after liftoff (it then holds {1} m/s and needs {2} m/s).",
              "Le booster est coupé environ {0} s après le décollage (il a alors {1} m/s et en demande {2}).");
            t("The booster is cut about {0} s after liftoff, when the ascent burn ends (it then holds {1} m/s and needs {2} m/s).",
              "Le booster est coupé environ {0} s après le décollage, à la fin de la poussée (il a alors {1} m/s et en demande {2}).");
            t("The booster keeps spare Δv over the whole predicted ascent.", "Le booster garde du Δv en surplus pendant toute la montée prévue.");
            t("{0} The upper stack was not checked.", "{0} L'étage supérieur n'a pas été vérifié.");
            t("{0} The upper stack could not be checked ({1}).", "{0} L'étage supérieur n'a pas pu être vérifié ({1}).");
            t("{0} But {1}.", "{0} Mais {1}.");
            t("{0} {1}. Little room: {2}.", "{0} {1}. Peu de marge : {2}.");
            t("an early cut and little spare on the upper stack", "coupure tôt et peu de surplus sur l'étage supérieur");
            t("the cut falls close to the earliest allowed moment", "la coupure tombe près du plus tôt autorisé");
            t("the upper stack has little spare", "l'étage supérieur a peu de surplus");
            t("the upper stack has {0} m/s for the {1} m/s the goal still needs ({2} m/s spare)",
              "l'étage supérieur a {0} m/s pour les {1} m/s qu'il reste à faire ({2} m/s de surplus)");
            t("the upper stack falls {0} m/s short (has {1} m/s, needs {2} m/s)", "il manque {0} m/s à l'étage supérieur (il a {1} m/s, il en faut {2})");
            t("no upper stage list", "pas de liste des étages supérieurs");
            t("a stage of the upper stack has a Δv that is not a number", "un étage supérieur a un Δv illisible");

            // Goal fallback
            t("The original goal needs {0} m/s and the upper stack has {1} m/s: no lower goal is needed.",
              "L'objectif d'origine demande {0} m/s et l'étage supérieur en a {1} : pas besoin d'objectif réduit.");
            t("No lower goal fits: the original needs {0} m/s and the upper stack has {1} m/s. Only expending the booster reaches a goal.",
              "Aucun objectif réduit : l'origine demande {0} m/s et l'étage supérieur en a {1}. Seul le sacrifice du booster convient.");
            t("The original goal needs {0} m/s and the upper stack has {1} m/s. Recommended: {2} (needs {3} m/s).",
              "L'objectif d'origine demande {0} m/s et l'étage supérieur en a {1}. Conseillé : {2} (demande {3} m/s).");

            // Start warnings
            t("With quick load off, a failed return attempt is final: the game cannot be reloaded to try the booster again, so a booster lost in the attempt stays lost.",
              "Sans chargement rapide, un retour raté est définitif : impossible de recharger, le booster perdu reste perdu.");
            t("The return plan has nothing to check (no facts were read).", "Le plan de retour n'a rien à vérifier (aucune donnée lue).");
            t("No booster stage: no stage can be separated as a recoverable booster.", "Pas d'étage booster : aucun étage ne peut être séparé comme booster récupérable.");
            t("Choose the stage in the Lift tab, or fix what keeps the plan from proposing one.", "Choisissez l'étage dans l'onglet Décollage, ou corrigez ce qui empêche le plan d'en proposer un.");
            t("The booster stage was proposed by the plan, not chosen by you.", "L'étage booster a été proposé par le plan, pas choisi par vous.");
            t("Check it in the Lift tab; choosing it yourself changes nothing else.", "Vérifiez-le dans l'onglet Décollage ; le choisir vous-même ne change rien d'autre.");
            t("The booster could not be measured: {0}.", "Le booster n'a pas pu être mesuré : {0}.");
            t("Its dry mass, propellant, thrust and Isp come from the parts the separation stage drops.",
              "Masse à vide, ergols, poussée et Isp viennent des pièces larguées par la séparation.");
            t("The booster has no command part: nothing can fly it back.", "Le booster n'a pas de pièce de commande : rien ne peut le ramener.");
            t("A probe core in the stage the booster drops gives it control.", "Une sonde dans l'étage largué lui donnera le contrôle.");
            t("The booster's command part needs a crew: it cannot fly itself.", "La pièce de commande du booster demande un équipage : il ne peut pas voler seul.");
            t("Use a probe core on the booster, or expect to expend it.", "Mettez une sonde sur le booster, ou prévoyez de le perdre.");
            t("The booster's command part has no electric charge of its own.", "La pièce de commande du booster n'a pas de charge électrique propre.");
            t("Add a battery to the stage the booster drops.", "Ajoutez une batterie à l'étage largué.");
            t("The booster has no source of electric charge of its own (battery, panel, cell).", "Le booster n'a aucune source d'électricité propre (batterie, panneau, pile).");
            t("Its command part runs on what it holds when it separates.", "Sa pièce de commande tourne sur ce qu'elle contient à la séparation.");
            t("The booster has nothing to steer with (reaction wheels, RCS or gimbal).", "Le booster n'a rien pour s'orienter (roues de réaction, RCS ou cardan).");
            t("The flip and the landing need attitude control.", "Le retournement et l'atterrissage demandent un contrôle d'attitude.");
            t("Whether fuel crossfeed links the booster to the upper stack could not be read.", "Impossible de savoir si l'alimentation croisée relie le booster à l'étage supérieur.");
            t("The plan measures the propellant in the booster's tanks, which covers crossfeed, but cannot warn about a draining link.",
              "Le plan mesure les ergols du booster, alimentation croisée comprise, mais ne peut pas signaler une liaison qui le vide.");
            t("Redux \"Create Recovery Points\" is off: no recovery point is saved for the booster.", "Redux « Create Recovery Points » est désactivé : aucun point de récupération n'est enregistré pour le booster.");
            t("The return can still be flown by hand after the separation; the automatic replay will not exist.",
              "Le retour reste possible à la main après la séparation ; le rejeu automatique n'existera pas.");
            t("Whether Redux creates recovery points could not be read.", "Impossible de savoir si Redux crée des points de récupération.");
            t("Redux's recovery point save delay could not be read.", "Le délai d'enregistrement de Redux est illisible.");
            t("Redux saves the recovery point {0} s after the separation (more than {1} s).", "Redux enregistre le point {0} s après la séparation (plus de {1} s).");
            t("Pausing or switching vessel before the point exists blocks the save.", "Mettre en pause ou changer de vaisseau avant bloque l'enregistrement.");
            t("Quick load is off: a failed attempt is final.", "Chargement rapide désactivé : un essai raté est définitif.");
            t("Whether quick load is allowed could not be read; if it is off, a failed attempt is final.",
              "Impossible de savoir si le chargement rapide est permis ; sinon un essai raté est définitif.");

            // Booster pick and model
            t("stage {0} drops nothing", "l'étage {0} ne largue rien");
            t("stage {0} would drop the part that holds the control (the upper stage's command part)", "l'étage {0} larguerait la pièce de commande");
            t("stage {0} would drop a docking port", "l'étage {0} larguerait un port d'amarrage");
            t("stage {0} would drop a parachute", "l'étage {0} larguerait un parachute");
            t("stage {0} would drop landing legs", "l'étage {0} larguerait des pieds");
            t("stage {0} drops no engine, so nothing could fly back", "l'étage {0} ne largue aucun moteur : rien ne pourrait revenir");
            t("no stage list to choose a booster stage from", "pas de liste d'étages pour choisir un booster");
            t("stage {0} is not in the stage list", "l'étage {0} n'est pas dans la liste");
            t("stage {0} burns out at {1} km, above the atmosphere ({2} km): too fast and too high to bring back",
              "l'étage {0} s'éteint à {1} km, au-dessus de l'atmosphère ({2} km) : trop vite et trop haut pour revenir");
            t("the burn-out altitude of stage {0} is not known, so it is proposed without that check",
              "l'altitude d'extinction de l'étage {0} est inconnue : proposé sans ce contrôle");
            t("no stage qualifies as a booster", "aucun étage ne convient comme booster");
            t("the booster takes a command part with it (its own control source)", "le booster emporte une pièce de commande (contrôle propre)");
            t("chosen stage {0} burns out at {1} km, above the atmosphere: the return may not be possible",
              "l'étage choisi {0} s'éteint à {1} km, au-dessus de l'atmosphère : le retour peut être impossible");
            t("booster not valid: {0}", "booster non valide : {0}");
            t("booster model not valid: {0}", "modèle du booster non valide : {0}");
            t("invalid booster dry mass ({0} t)", "masse à vide du booster non valide ({0} t)");
            t("invalid booster propellant ({0} t)", "ergols du booster non valides ({0} t)");
            t("the booster has no engine", "le booster n'a pas de moteur");
            t("the booster engines give no thrust ({0} kN)", "les moteurs du booster ne poussent pas ({0} kN)");
            t("invalid booster Isp ({0} s)", "Isp du booster non valide ({0} s)");

            // Return plan (pad)
            t("the chosen place is on {0}, the vessel is at {1}", "le lieu choisi est sur {0}, le vaisseau est à {1}");
            t("Return plan: the chosen place ({0}) is on {1}, the vessel is at {2}.", "Plan de retour : le lieu choisi ({0}) est sur {1}, le vaisseau est à {2}.");
            t("return plan: {0}", "plan de retour : {0}");
            t("Return plan: {0}", "Plan de retour : {0}");
            t("the plan failed: {0}: {1}", "le calcul a échoué : {0} : {1}");
            t("the plan has no place, solver or ascent prediction", "le plan n'a ni lieu, ni solveur, ni prédiction de montée");
            t("no booster stage", "pas d'étage booster");
            t("no booster model", "pas de modèle du booster");
            t("the ascent prediction failed", "la prédiction de montée a échoué");
            t("the ascent prediction failed: {0}", "la prédiction de montée a échoué : {0}");
            t("the booster burns together with engines that stay (parallel staging), which the plan cannot predict yet",
              "le booster brûle avec des moteurs qui restent (étagement parallèle), que le plan ne sait pas encore prédire");
            t("the booster's burn is not one of the stages of the ascent prediction", "la poussée du booster n'est pas un des étages de la montée prévue");
            t("the ascent burn ends before the margin runs out, but no moment to separate was found after it",
              "la poussée de montée finit avant d'épuiser la marge, mais aucun moment de séparation n'a été trouvé ensuite");
            t("the upper stack's Δv could not be read, so it was not checked", "Δv de l'étage supérieur illisible : non vérifié");
            t("the ascent flown with the early cut did not reach the goal, so the upper stack was not checked",
              "la montée avec coupure anticipée n'atteint pas l'objectif : étage supérieur non vérifié");
            t("return plan: the start is refused: {0}", "plan de retour : démarrage refusé : {0}");
            t("the vessel, its body, its parts or its stages cannot be read", "le vaisseau, son corps, ses pièces ou ses étages sont illisibles");

            // Early separation
            t("return: not armed: {0}; Lift flies as usual", "retour : non armé : {0} ; le décollage continue normalement");
            t("return: not armed: the plan has no verdict", "retour : non armé : le plan n'a pas de verdict");
            t("the plan is a conflict and the choice is to expend the booster", "le plan est en conflit et le choix est de sacrifier le booster");
            t("return: not armed: no booster stage was picked", "retour : non armé : aucun étage booster choisi");
            t("return: not armed: the booster model is not valid ({0})", "retour : non armé : modèle du booster non valide ({0})");
            t("return: not armed: the booster burns together with engines that stay (parallel staging): it cannot be cut alone",
              "retour : non armé : le booster brûle avec des moteurs qui restent (étagement parallèle) : impossible de le couper seul");
            t("return: not armed: stage {0} may not be fired for the separation ({1}); the ascent goes on without an early separation",
              "retour : non armé : l'étage {0} ne doit pas être déclenché ({1}) ; la montée continue sans séparation anticipée");
            t("return: not armed: the booster read does not match the picked stage", "retour : non armé : le booster lu ne correspond pas à l'étage choisi");
            t("return: armed for stage {0} ({1}, choice {2})", "retour : armé pour l'étage {0} ({1}, choix {2})");
            t("Lift left the ascent", "le décollage a quitté la montée");
            t("there is no active vessel", "aucun vaisseau actif");
            t("no active vessel", "aucun vaisseau actif");
            t("something that must stay", "quelque chose qui doit rester");
            t("it drops nothing", "il ne largue rien");
            t("no stage left", "plus d'étage");
            t("stopped from outside", "arrêté de l'extérieur");
            t("the active vessel changed before liftoff", "le vaisseau actif a changé avant le décollage");
            t("the thrust did not settle", "la poussée ne s'est pas stabilisée");
            t("the stage was not fired: {0}", "l'étage n'a pas été déclenché : {0}");
            t("the stage could not be fired: {0}", "impossible de déclencher l'étage : {0}");
            t("the booster is gone; the next stage is left to the player", "le booster est parti ; l'étage suivant est laissé au joueur");
            t("the next stage could not be fired: {0} (light the upper stack yourself)", "impossible de déclencher l'étage suivant : {0} (allumez l'étage supérieur vous-même)");
            t("no upper engine is lit and the next stage was not fired: {0} (light the upper stack yourself)",
              "aucun moteur supérieur allumé et l'étage suivant non déclenché : {0} (allumez-le vous-même)");
            t("the next stage was fired but no upper engine is lit {0} s later (light the upper stack yourself)",
              "étage déclenché mais aucun moteur supérieur allumé après {0} s (allumez-le vous-même)");
            t("cut refused: {0} lit engine(s) belong to the upper stack (parallel or hot staging: the booster cannot be cut alone). {1}",
              "coupure refusée : {0} moteur(s) allumé(s) de l'étage supérieur (étagement parallèle ou à chaud). {1}");
            t("the booster's engines did not quiet within {0} s of the throttle hold: {1}; nothing was fired",
              "les moteurs du booster ne se sont pas tus {0} s après la coupure : {1} ; rien n'a été déclenché");
        }
    }
}
