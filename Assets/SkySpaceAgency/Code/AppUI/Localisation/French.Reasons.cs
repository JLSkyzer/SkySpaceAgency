namespace SkySpaceAgency.AppUI.Localisation
{
    static partial class FrenchTable
    {
        // Reasons the pilots and planners give for refusing, waiting or stopping. They reach the screen
        // inside a status line ("Cannot plan: ...", "Refused: ..."), which translates them again.
        static void Reasons(Add t)
        {
            // Landing: capsule, service module, precision, reentry
            t("two parts share the id {0}.", "deux pièces ont l'identifiant {0}.");
            t("the controlling part is not on the parachutes' side of the decoupler: the game would keep the service module active.",
              "la pièce de commande n'est pas du côté des parachutes : le jeu garderait le module de service actif.");
            t("no controlling part, and the root part is on the service module: the game would keep the service module active.",
              "aucune pièce de commande et la pièce racine est sur le module de service : le jeu garderait celui-ci actif.");
            t("a decoupler between the capsule and the service module has an unknown explosive node (or is an omni decoupler).",
              "un découpleur entre la capsule et le module de service a un nœud explosif inconnu (ou il est omnidirectionnel).");
            t("the next stage ({0}) cuts {1} of the {2} links between the capsule and the rest: parts would stay attached.",
              "l'étage suivant ({0}) coupe {1} des {2} liaisons entre la capsule et le reste : des pièces resteraient attachées.");
            t("the next stage ({0}) also activates {1} part(s) on the capsule.", "l'étage suivant ({0}) active aussi {1} pièce(s) de la capsule.");
            t("No touchdown after 4 h of flight in the air ({0} steps)", "Pas de toucher après 4 h de vol dans l'air ({0} pas)");
            t("Skips out of the atmosphere {0} times", "Rebondit {0} fois hors de l'atmosphère");
            t("Deorbit {0} m/s at T+{1}, expected within about {2} km", "Désorbitation {0} m/s à T+{1}, précision attendue d'environ {2} km");
            t("Deorbit {0} m/s at T+{1}, expected within about {2} km (uncalibrated: apply the suggested drag scale after the first return)",
              "Désorbitation {0} m/s à T+{1}, précision attendue d'environ {2} km (non calibrée : appliquez le coefficient de traînée proposé après le premier retour)");
            t("{0} — budget not checked: {1}", "{0} — budget non vérifié : {1}");
            t("terrain read {0} at sample {1} of {2}", "lecture du relief {0} au point {1} sur {2}");
            t("terrain read failed at sample {0} of {1} ({2}: {3})", "lecture du relief impossible au point {0} sur {1} ({2} : {3})");
            t("standing still with the engines throttled down", "immobile, moteurs au ralenti");
            t("no game session", "aucune partie en cours");
            t("orbit not read", "orbite illisible");
            t("orbit not read ({0})", "orbite illisible ({0})");
            t("the vessel has no control owner and no root part.", "le vaisseau n'a ni pièce de commande ni pièce racine.");
            t("surface object '{0}' not found on {1} (the home world's local space is probably not loaded)",
              "objet « {0} » introuvable sur {1} (le monde d'origine n'est sans doute pas chargé)");
            t("the game gives no spawn name for Launchpad_1", "le jeu ne donne pas le nom du pas de tir");
            t("unusable coordinates from '{0}' on {1} ({2}, {3})", "coordonnées inutilisables pour « {0} » sur {1} ({2}, {3})");

            t("two parts share the id {0}", "deux pièces ont l'identifiant {0}");

            // Lift: ascent prediction, booster separation
            t("no thrust in the current stage", "aucune poussée dans l'étage actuel");
            t("no stage data", "aucune donnée d'étage");
            t("no fuel use for stage {0}", "aucune consommation pour l'étage {0}");
            t("every choice failed in the prediction", "la prévision a échoué pour tous les choix");
            t("an exception stopped the sequence ({0}: {1})", "une erreur a arrêté la séquence ({0} : {1})");
            t("the part tree could not be read ({0})", "impossible de lire les pièces du vaisseau ({0})");
            t("the next activation is stage {0}, not the booster's stage {1}", "le prochain déclenchement est l'étage {0}, pas celui du booster ({1})");
            t("the stage would drop {0}", "l'étage larguerait {0}");
            t("the stage would drop parts that are not the booster's", "l'étage larguerait des pièces qui ne sont pas au booster");
            t("the stage would not keep every part of the upper stack", "l'étage ne garderait pas tout l'étage supérieur");
            t("activation {0} would drop {1}", "le déclenchement {0} larguerait {1}");
            t("activation {0} would drop {1} part(s)", "le déclenchement {0} larguerait {1} pièce(s)");
            t("activation {0} holds no engine", "le déclenchement {0} n'a aucun moteur");
            t("its return place is {0}", "son lieu de retour est {0}");
            t("the return place could not be carried over, choose it on the Return tab",
              "le lieu de retour n'a pas pu être repris, choisissez-le dans l'onglet Retour");
            t("no game world to act on", "aucune partie sur laquelle agir");
            t("the sequence settings are not valid numbers: nothing will be done", "réglages de séquence non valides : rien ne sera fait");
            t("the clock was not a number for {0} ticks", "horloge illisible pendant {0} images");
            t("the clock went back ({0} s to {1} s: a reload?)", "l'horloge a reculé ({0} s à {1} s : un rechargement ?)");
            t("the sequence took more than {0} s in phase {1}", "la séquence a dépassé {0} s dans la phase {1}");
            t("a stage was fired by someone else ({0} stage(s), last active {1} -> {2}, {3}): the plan stands down",
              "un étage a été déclenché par quelqu'un d'autre ({0} étage(s), dernier actif {1} -> {2}, {3}) : le plan s'arrête");
            t("booster parts left the vessel ({0} of {1} still attached) without our cut",
              "des pièces du booster sont parties sans notre coupure ({0} sur {1} encore attachées)");
            t("the facts could not be read", "l'état du vaisseau est illisible");
            t("the active vessel changed while the throttle was held", "le vaisseau actif a changé pendant la coupure des gaz");
            t("the booster still gives {0} kN (quiet is {1} kN or less)", "le booster pousse encore à {0} kN (seuil : {1} kN)");
            t("the split could not be checked {0} s after the activation (the facts could not be read)",
              "séparation invérifiable {0} s après le déclenchement (état du vaisseau illisible)");
            t("the verdict is {0}{1}", "le verdict est {0}{1}");
            t("the guard refuses it", "le garde-fou refuse");
            t("it would drop {0}", "cela larguerait {0}");
            t("the ascent prediction failed{0}", "la prévision de montée a échoué{0}");
            t("{0} (choose Auto in \"Booster to recover\")", "{0} (choisissez Auto dans « Booster à récupérer »)");
            t("{0} orbit at {1} km", "orbite {0} à {1} km");
            t("{0} s after liftoff", "{0} s après le décollage");
            t("{0} s after liftoff (the ascent burn ends)", "{0} s après le décollage (fin de la poussée de montée)");
            t("the body does not turn here (or the pad is at a pole): the heading cannot be placed, the ascent is flown without the surface's own speed",
              "le corps ne tourne pas ici (ou le pas de tir est à un pôle) : cap impossible à placer, montée calculée sans la vitesse du sol");
            t("Guided profile (vertical to {0} km, 45° at {1} km, 1° at {2} km, max throttle {3}%)",
              "profil guidé (vertical jusqu'à {0} km, 45° à {1} km, 1° à {2} km, gaz max {3} %)");
            t("Gravity Turn model at the Kick and Hold sliders", "modèle Gravity Turn avec les curseurs Kick et Hold");
            t("the vessel is not on the ground: the plan assumes the launch starts from where it is",
              "le vaisseau n'est pas au sol : le plan suppose un départ d'ici");
            t("the stages' Δv could not be read ({0}): the upper stack is not checked", "Δv des étages illisible ({0}) : l'étage supérieur n'est pas vérifié");
            t("the stage could not be read: {0}: {1}", "étage illisible : {0} : {1}");

            // Return plan: planner, fallback goal, upper stage, separation trigger, engines
            t("the booster model is not valid", "modèle du booster non valide");
            t("no return place", "aucun lieu de retour");
            t("the return place has no valid latitude and longitude", "le lieu de retour n'a pas de latitude et de longitude valides");
            t("the separation state is not a finite number", "état à la séparation non valide");
            t("no boostback solver", "aucun calcul de boostback");
            t("the plan parameters are not valid numbers (surface gravity is required)", "paramètres du plan non valides (la gravité au sol est requise)");
            t("the boostback solver failed: {0}", "le calcul du boostback a échoué : {0}");
            t("the return case is not valid", "cas de retour non valide");
            t("the boostback burn is not a valid number", "poussée de boostback non valide");
            t("fewer than two ascent samples", "moins de deux points de montée");
            t("no valid booster model", "aucun modèle de booster valide");
            t("invalid lead", "avance non valide");
            t("the ascent samples are not in strictly increasing time", "les points de montée ne sont pas dans l'ordre du temps");
            t("the plan could not be computed at any sample of the ascent", "le plan n'a pu être calculé en aucun point de la montée");
            t("no state or booster model at the end of the ascent burn", "ni état ni modèle du booster à la fin de la montée");
            t("the booster keeps spare Δv over the whole predicted ascent: no cut is needed before it burns out",
              "le booster garde du Δv en réserve sur toute la montée prévue : aucune coupure avant l'épuisement");
            t("the booster never holds enough Δv for its return in the predicted ascent",
              "le booster n'a jamais assez de Δv pour son retour dans la montée prévue");
            t("the slack has no clean crossing in the predicted ascent (samples missing around it)",
              "moment de coupure introuvable dans la montée prévue (points manquants)");
            t("heat is not judged by the plan: Land's heat guard handles the entry",
              "le plan ne juge pas la chaleur : la protection thermique de l'atterrissage gère la rentrée");
            t("The booster is cut about {0} s after liftoff (it then holds {2} m/s and needs {3} m/s).",
              "Le booster est coupé environ {0} s après le décollage (il lui reste alors {2} m/s, il en faut {3}).");
            t("The booster is cut about {0} s after liftoff{1} (it then holds {2} m/s and needs {3} m/s).",
              "Le booster est coupé environ {0} s après le décollage{1} (il lui reste alors {2} m/s, il en faut {3}).");
            t(", when the ascent burn ends", ", à la fin de la poussée de montée");
            t("no place or no finite state", "aucun lieu ou état non valide");
            t("the position has no length", "position non valide");
            t("the original goal has no valid Δv", "l'objectif d'origine n'a pas de Δv valide");
            t("the upper stack's Δv is not a valid number", "Δv de l'étage supérieur non valide");
            t("the fallback settings are not valid numbers", "réglages de repli non valides");
            t("empty candidate", "choix vide");
            t("its Δv is not a valid number", "son Δv n'est pas valide");
            t("it cannot be compared with the original goal", "non comparable à l'objectif d'origine");
            t("an orbit at {0} km is not clear of the atmosphere ({1} km + {2} km)", "une orbite à {0} km est trop près de l'atmosphère ({1} km + {2} km)");
            t("needs {0} m/s, the upper stack has {1} m/s", "il faut {0} m/s, l'étage supérieur a {1} m/s");
            t("the Δv the ascent still needs after the cut is not a valid number", "Δv restant à fournir après la coupure non valide");
            t("the goal reserve is not a valid number", "réserve de l'objectif non valide");
            t("the upper stage budget could not be evaluated", "budget de l'étage supérieur impossible à évaluer");
            t("; with all of it the stack would escape", " ; avec tout ce Δv, l'étage quitterait le corps");
            t("no tick yet", "pas encore commencé");
            t("one shot: the trigger already decided", "la décision est déjà prise");
            t("the trigger settings are not valid numbers: no decision", "réglages non valides : pas de décision");
            t("the clock is not usable this tick: no decision", "horloge inutilisable : pas de décision");
            t("a read failed this tick: no decision", "une lecture a échoué : pas de décision");
            t("the plan could not be computed ({0}): no decision", "plan impossible à calculer ({0}) : pas de décision");
            t("time since liftoff, altitude or dynamic pressure is not a number: no decision",
              "temps, altitude ou pression dynamique illisible : pas de décision");
            t("{0} s after liftoff, not before {1} s", "{0} s après le décollage, pas avant {1} s");
            t("altitude {0} m, not below {1} m", "altitude {0} m, pas sous {1} m");
            t("not recoverable yet: {0}", "pas encore récupérable : {0}");
            t("recoverability lost, but a cut is held back: {0}", "récupération perdue, mais la coupure est retenue : {0}");
            t("unrecoverable in atmosphere: the booster stopped being recoverable ({0}) while the dynamic pressure is {1} kPa, above {2} kPa",
              "irrécupérable dans l'atmosphère : booster perdu ({0}) avec une pression dynamique de {1} kPa, au-dessus de {2} kPa");
            t("recoverability lost ({0}) for {1} ticks: cutting now, the closest left to the last moment it was recoverable",
              "récupération perdue ({0}) depuis {1} images : coupure immédiate, au plus près du dernier moment possible");
            t("recoverability lost ({0}): confirming {1}/{2}", "récupération perdue ({0}) : confirmation {1}/{2}");
            t("the slack is not a number: no decision", "marge illisible : pas de décision");
            t("slack {0} m/s above the lead {1} m/s", "marge {0} m/s, au-dessus de l'avance de {1} m/s");
            t("slack {0} m/s is at the lead {1} m/s, but a cut is held back: {2}", "marge {0} m/s à l'avance de {1} m/s, mais la coupure est retenue : {2}");
            t("unrecoverable in atmosphere: slack {0} m/s while the dynamic pressure is {1} kPa, above {2} kPa",
              "irrécupérable dans l'atmosphère : marge {0} m/s avec une pression dynamique de {1} kPa, au-dessus de {2} kPa");
            t("slack {0} m/s is at the lead {1} m/s, waiting for the dynamic pressure ({2} kPa) to fall under {3} kPa",
              "marge {0} m/s à l'avance de {1} m/s, attente d'une pression dynamique ({2} kPa) sous {3} kPa");
            t("the ascent burn is over with {0} m/s to spare: separating before the next burn spends the booster's reserve",
              "montée finie avec {0} m/s de marge : séparation avant que la poussée suivante n'entame la réserve du booster");
            t("the ascent burn is over: confirming {0}/{1}", "montée finie : confirmation {0}/{1}");
            t("slack {0} m/s <= lead {1} m/s", "marge {0} m/s <= avance {1} m/s");
            t("slack {0} m/s <= lead {1} m/s for {2} ticks", "marge {0} m/s <= avance {1} m/s depuis {2} images");
            t("slack {0} m/s <= lead {1} m/s (already past it by more than the lead: no debounce)",
              "marge {0} m/s <= avance {1} m/s (déjà largement dépassée : sans attendre)");
            t("slack {0} m/s <= lead {1} m/s: confirming {2}/{3}", "marge {0} m/s <= avance {1} m/s : confirmation {2}/{3}");
            t("maximum thrust is not a finite number >= 0", "poussée max non valide");
            t("minimum thrust fraction is not within 0..1", "poussée mini hors de 0..1");
            t("ignitions left is below -1", "nombre d'allumages non valide");
            t("engine '{0}' ignored: {1}", "moteur « {0} » ignoré : {1}");
            t("{0}the required thrust must be a number above 0", "{0}la poussée demandée doit être supérieure à 0");
            t("{0}the minimum-thrust limit must be a number >= 0 or infinity", "{0}la limite de poussée mini doit être >= 0 ou infinie");
            t("{0}ignitions short: needs {1} kN, only {2} kN can be lit; engine(s) {3} cannot be lit again ({4} kN more)",
              "{0}pas assez d'allumages : il faut {1} kN, seuls {2} kN peuvent s'allumer ; moteur(s) {3} non rallumables ({4} kN de plus)");
            t("{0}thrust short: at most {1} kN reachable with {2} engine(s), needs {3} kN",
              "{0}poussée insuffisante : {1} kN au plus avec {2} moteur(s), il en faut {3}");
            t("can be cut; relight possible ({0} ignition(s))", "peut être coupé ; rallumage possible ({0} allumage(s))");
            t("can be cut but cannot be lit again ({0}); no later burn needs it", "peut être coupé, sans rallumage ({0}) ; aucune poussée suivante n'en a besoin");
            t("no restart", "non rallumable");
            t("may hand over to Land", "peut passer la main à l'atterrissage");
            t("no hand-over: {0}{1}", "pas de relais : {0}{1}");

            // Return places
            t("the file is empty", "le fichier est vide");
            t("the file has text after the JSON value", "le fichier a du texte après le JSON");
            t("the file is not valid JSON: {0}", "le fichier n'est pas un JSON valide : {0}");
            t("the file does not hold a JSON object", "le fichier ne contient pas un objet JSON");
            t("unsupported version {0} (this build reads version {1})", "version {0} non prise en charge (cette version lit la {1})");
            t("the id '{0}' is reserved for built-in places", "l'identifiant « {0} » est réservé aux lieux intégrés");
            t("a place with the id '{0}' already exists", "un lieu « {0} » existe déjà");
            t("no place with the id '{0}'", "aucun lieu « {0} »");
            t("vessel read: {0}: {1}", "lecture du vaisseau : {0} : {1}");
            t("unusable radius for {0}", "rayon inutilisable pour {0}");
            t("body radius read: {0}: {1}", "lecture du rayon : {0} : {1}");
            t("{0} has no surface provider", "{0} n'a pas de relief lisible");
            t("unusable terrain height on {0}", "altitude du relief inutilisable sur {0}");
            t("terrain read: {0}: {1}", "lecture du relief : {0} : {1}");
            t("KSC pad read: {0}: {1}", "lecture du pas de tir : {0} : {1}");
            t("cannot open the map: ViewController.DataProvider is null", "impossible d'ouvrir la carte");
            t("cannot open the map: {0}: {1}", "impossible d'ouvrir la carte : {0} : {1}");

            // Rendezvous and docking
            t("Transfer to {0} into a {1} km orbit ({2}), aimed at {3}'s plane ({4}°): {5}° left after the arrival correction ({6} m/s plane match).",
              "Transfert vers {0}, orbite de {1} km ({2}), visant le plan de {3} ({4}°) : {5}° restants après la correction d'arrivée ({6} m/s d'alignement).");
            t("{0} s before the arrival, under {1} s: the brake absorbs the error", "{0} s avant l'arrivée, moins de {1} s : le freinage absorbe l'erreur");
            t("no intercept from the actual state reaches the stand-off point at the planned time",
              "aucune interception depuis l'état actuel n'atteint le point d'arrêt à l'heure prévue");
            t("{0} m/s, the path already passes {1} m from the stand-off point", "{0} m/s, la trajectoire passe déjà à {1} m du point d'arrêt");
            t("{0} m/s, the path would pass {1} m from the stand-off point", "{0} m/s, la trajectoire passerait à {1} m du point d'arrêt");
            t("{0} m from the target at {1} m/s", "{0} m de la cible à {1} m/s");
            t("{0} m from the target at {1} m/s (wanted under {2} m and {3} m/s)", "{0} m de la cible à {1} m/s (voulu : moins de {2} m et {3} m/s)");
            t("the ports latched during the hold", "les ports se sont accrochés pendant l'arrêt");
            t("the body has no gravitational parameter", "le corps n'a pas de paramètre gravitationnel");
            t("the active vessel holds both vessels' parts", "le vaisseau actif contient les pièces des deux vaisseaux");
            t("the vessel change merged both vessels", "le changement de vaisseau a fusionné les deux");

            // Docking phases, as the pilot's status line names them
            t("Hold50", "arrêt à 50 m");
            t("Approach10", "approche à 10 m");
            t("Hold10", "arrêt à 10 m");
            t("Final", "approche finale");
            t("Backoff", "recul");

            // Transfers
            t("no flyby of {0} fits", "aucun survol de {0} ne convient");
            t("the best gravity assist ({0}) is longer than the maximum trip", "la meilleure assistance ({0}) dépasse la durée maximale");
            t("no gravity assist found", "aucune assistance gravitationnelle trouvée");
            t("no gravity assist found ({0})", "aucune assistance gravitationnelle trouvée ({0})");
            t("{0} (assist search stopped: time budget)", "{0} (recherche d'assistance arrêtée : temps imparti)");
            t("Body {0} has no name.", "Un corps ({0}) n'a pas de nom.");
            t("Two bodies are named {0}: the name index would be ambiguous.", "Deux corps s'appellent {0} : ambigu.");
            t("The game's body {0} is missing.", "Le corps {0} est absent du jeu.");
            t("The game's body {0} has no name.", "Le corps {0} du jeu n'a pas de nom.");
            t("Two bodies are named {0}: transfers cannot tell them apart.", "Deux corps s'appellent {0} : les transferts ne peuvent pas les distinguer.");
            t("The parent of {0} is not in the game's body list.", "Le corps parent de {0} n'est pas dans la liste du jeu.");
            t("The game gives no orbit for {0}.", "Le jeu ne donne aucune orbite pour {0}.");
            t("The game's values for {0} are not usable (mu {1}, radius {2}, SOI {3}, atmosphere {4}).",
              "Valeurs du jeu inutilisables pour {0} (mu {1}, rayon {2}, SOI {3}, atmosphère {4}).");
            t("unknown error", "erreur inconnue");
            t("The game lists stage {0} twice.", "Le jeu liste l'étage {0} deux fois.");
            t("the planned SOI exit from {0} did not happen (the plan gives no time for it)", "la sortie prévue de la sphère de {0} n'a pas eu lieu");
            t("the planned SOI change into {0} did not happen (the plan gives no time for it)", "l'entrée prévue dans la sphère de {0} n'a pas eu lieu");
            t("body #{0} (not in the saved names)", "corps n° {0} (absent des noms enregistrés)");
            t("{0} (the departure asymptote is still {1}° out of this plane after {2} rounds: the Transfer tab will plan the rest)",
              "{0} (la direction de départ reste à {1}° de ce plan après {2} passes : l'onglet Transfert calculera le reste)");

            // VAB import
            t("(not unlocked)", "(non débloquée)");
            t("(unknown part)", "(pièce inconnue)");
        }
    }
}
