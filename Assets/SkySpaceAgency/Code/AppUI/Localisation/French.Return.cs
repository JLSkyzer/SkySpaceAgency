namespace SkySpaceAgency.AppUI.Localisation
{
    static partial class FrenchTable
    {
        // The Return tab (return points included), the Return pilot and its gates.
        static void Return(Add t)
        {
            // Tab
            t("Planned: Start flies separation, flip, boostback and coast, then hands over to Land for the entry and the landing",
              "Prévu : Démarrer fait la séparation, le retournement, le boostback et la croisière, puis passe la main à Atterrir pour la rentrée et l'atterrissage");
            t("Separation", "Séparation");
            t("Clearance", "Dégagement");
            t("Flip", "Retournement");
            t("Landing burn", "Atterrissage");
            t("Distance over 60 m", "Distance de plus de 60 m");
            t("Upper stage out of the plume", "Étage supérieur hors du jet");
            t("Paths never closer than 40 m", "Trajectoires jamais à moins de 40 m");
            t("Redux's impact prediction is off (or set to a fixed attitude): Return cannot fly to a point without it.",
              "La prédiction d'impact de Redux est désactivée (ou en attitude fixe) : le retour ne peut pas viser un point sans elle.");
            t("Turn on impact prediction", "Activer la prédiction d'impact");
            t("Changes the game's settings: shows the impact prediction in the map and in flight view, and keeps your assumed attitude when it already works",
              "Change les réglages du jeu : affiche la prédiction d'impact sur la carte et en vol, et garde votre attitude supposée si elle marche déjà");
            t("Start Return on taking control", "Lancer le retour à la prise en main");
            t("Record the booster", "Enregistrer le booster");
            t("Ditch at sea if short", "Amerrir si trop court");
            t("Return profile", "Profil de retour");
            t("side view, downrange", "vue de côté, distance");
            t("Recovery budget", "Budget de retour");
            t("Δv to keep", "Δv à garder");
            t("Separate at", "Séparation à");
            t("Engines light only when all checks pass", "Les moteurs s'allument seulement si tous les contrôles passent");
            t("the Abort button", "le bouton Abandonner");
            t("Stage 1 · booster", "Étage 1 · booster");
            t("3 engines · grid fins · legs", "3 moteurs · grilles · pieds");
            t("Recovery Computer found (SM)", "Ordinateur de récupération trouvé (SM)");
            t("Start reads the active vessel", "Démarrer lit le vaisseau actif");
            t("engine and stage counts could not be read", "nombre de moteurs et d'étages illisible");
            t("Recovery computer: not used (Return flies the booster itself)", "Ordinateur de récupération : non utilisé (le retour pilote le booster)");
            t("1 engine", "1 moteur");
            t("{0} engines", "{0} moteurs");
            t("1 stage", "1 étage");
            t("{0} stages", "{0} étages");
            t("Redux recovery point found; Return flies the booster itself", "Point de récupération de Redux trouvé ; le retour pilote le booster");
            t("Redux recovery point found ({0}); Return flies the booster itself", "Point de récupération de Redux trouvé ({0}) ; le retour pilote le booster");
            t("Redux stage recovery: no recovery point for this booster. Not used: Return flies the booster itself",
              "Récupération d'étages de Redux : aucun point pour ce booster. Non utilisée : le retour pilote le booster");
            t("Redux stage recovery: not readable here. Not used: Return flies the booster itself",
              "Récupération d'étages de Redux : illisible ici. Non utilisée : le retour pilote le booster");
            t("* Landing is a placeholder: {0}, not a computed landing burn. Keep counts it and no entry burn: Land flies the entry and the landing and sizes its own burns.",
              "* L'atterrissage est forfaitaire : {0}, pas une poussée calculée. « Δv à garder » le compte, sans freinage de rentrée : Atterrir fait la rentrée et l'atterrissage et dimensionne ses poussées.");
            t("Land's boost-back reserve", "la réserve de boostback d'Atterrir");
            t("{0} m/s, Land's boost-back reserve", "{0} m/s, la réserve de boostback d'Atterrir");
            t("Planned, not built: ditching at sea. Return flies from the Start button, once a place is chosen.",
              "Prévu, pas encore fait : l'amerrissage. Le retour se lance avec Démarrer, une fois un lieu choisi.");
            t("Start flies the return, then Land takes it down (untested in game). Planned: ditching at sea",
              "Démarrer fait le retour, puis Atterrir le pose (non testé en jeu). Prévu : l'amerrissage");
            t("Replay the booster while in view", "Rejouer le booster tant qu'il est en vue");
            t("Replay range", "Portée du rejeu");
            t("After a separation, taking the booster with Redux's Fly starts the Return at once instead of waiting for the Return button",
              "Après une séparation, prendre le booster avec Fly de Redux lance le retour tout de suite, sans attendre le bouton Retour");
            t("Writes the booster's flight to the mod's flights folder while the Return flies it (5 Hz, nothing changes on screen)",
              "Écrit le vol du booster dans le dossier flights du mod pendant que le retour le pilote (5 Hz, rien ne change à l'écran)");
            t("After the Return, the booster keeps flying its recorded flight in the mission while you can see it, then stands landed from its touchdown time. Off: Redux's own merge (the booster is only there once landed). Not tested in game yet",
              "Après le retour, le booster rejoue son vol enregistré dans la mission tant que vous le voyez, puis reste posé à partir de l'heure de son toucher. Éteint : la fusion de Redux (le booster n'est là qu'une fois posé). Pas encore testé en jeu");
            t("The replay of the booster ends when it is farther than this from the vessel you fly",
              "Le rejeu du booster s'arrête quand il est plus loin que ça du vaisseau que vous pilotez");
            t("Planned: not built yet, so this switch does nothing", "Prévu : pas encore fait, cet interrupteur ne fait rien");
            t("keep-out cone", "cône interdit");
            t("flip + boostback", "retournement + boostback");
            t("separation", "séparation");
            t("pad", "pas de tir");
            t("CLEARANCE AT SEPARATION", "DÉGAGEMENT À LA SÉPARATION");
            t("entry burn", "freinage de rentrée");
            t("landing burn", "poussée d'atterrissage");
            t("upper stage", "étage supérieur");

            // Return points
            t("Return point", "Point de retour");
            t("Pick in view", "Choisir en vue");
            t("Opening the map…", "Ouverture de la carte…");
            t("Click the ground… (Esc)", "Cliquez le sol… (Échap)");
            t("Confirm delete", "Confirmer");
            t("Name", "Nom");
            t("Name of the place", "Nom du lieu");
            t("KSC · Landing pad 1", "KSC · Pad d'atterrissage 1");
            t("Kerbin · Landing barge", "Kerbin · Barge d'atterrissage");
            t("KSC · Pad 1", "KSC · Pad 1");
            t("0.10° S · 74.56° W · 2.3 km from the pad", "0,10° S · 74,56° O · à 2,3 km du pas de tir");
            t("No active vessel: {0}.", "Aucun vaisseau actif : {0}.");
            t("This rocket has no return point any more.", "Cette fusée n'a plus de point de retour.");
            t("'{0}' is the return point of this rocket.", "« {0} » est le point de retour de cette fusée.");
            t("No vessel position: {0}.", "Position du vaisseau inconnue : {0}.");
            t("A typed place needs the rocket's body: {0}.", "Un lieu saisi demande le corps de la fusée : {0}.");
            t("Not added: {0}.", "Non ajouté : {0}.");
            t("The place could not be added: {0}", "Impossible d'ajouter le lieu : {0}");
            t("Map picking is not available in this game version.", "Choix sur la carte indisponible dans cette version du jeu.");
            t("another pick started", "un autre choix a commencé");
            t("Pick in view works in the flight view: close the map first.", "Le choix en vue marche en vue de vol : fermez d'abord la carte.");
            t("Picking in the view needs an active vessel: {0}.", "Le choix en vue demande un vaisseau actif : {0}.");
            t("The {0} pick gave an unusable position: ignored.", "Le choix ({0}) a donné une position inutilisable : ignoré.");
            t("'{0}' is now '{1}'.", "« {0} » s'appelle maintenant « {1} ».");
            t("Not renamed: {0}.", "Non renommé : {0}.");
            t("The change failed: {0}", "La modification a échoué : {0}");
            t("Press Delete again to remove '{0}' for every rocket.", "Appuyez encore sur Supprimer pour retirer « {0} » pour toutes les fusées.");
            t("Deleted '{0}'; the rockets that aimed at it have no return point any more.", "« {0} » supprimé ; les fusées qui le visaient n'ont plus de point de retour.");
            t("Not deleted: {0}.", "Non supprimé : {0}.");
            t("Stock barge: position taken from game data, not checked in game.", "Barge de série : position tirée des données du jeu, non vérifiée en jeu.");
            t("No active vessel", "Aucun vaisseau actif");
            t("the return point belongs to a rocket: open one in flight", "le point de retour appartient à une fusée : ouvrez-en une en vol");
            t("No return point", "Aucun point de retour");
            t("choose a place in the list, or pick one on the map, in the view, or here", "choisissez un lieu dans la liste, sur la carte, en vue ou ici");
            t("Return point not available", "Point de retour indisponible");
            t("KSC pad not available here", "Pas de tir du KSC indisponible ici");
            t("the saved place is not in the list any more", "le lieu enregistré n'est plus dans la liste");
            t("The rocket's choice is kept; it shows again once the place is available.", "Le choix de la fusée est gardé ; il réapparaît quand le lieu est disponible.");
            t("This point is on {0} but the rocket is at {1}: choose a place on {2}.", "Ce point est sur {0} mais la fusée est à {1} : choisissez un lieu sur {2}.");
            t("From the vessel: {0}", "Depuis le vaisseau : {0}");
            t("This point is under the sea (terrain {0} m): a booster can only splash down there.", "Ce point est sous la mer (relief {0} m) : un booster ne peut qu'y amerrir.");
            t("'{0}' is on {1} but the rocket is at {2}: it cannot be chosen.", "« {0} » est sur {1} mais la fusée est à {2} : impossible de le choisir.");
            t("Picked", "Choisi");
            t("Point", "Point");
            t("Added '{0}'", "« {0} » ajouté");
            t("Added '{0}' and chosen for this rocket.", "« {0} » ajouté et choisi pour cette fusée.");
            t("Added '{0}'. It is on {1} but the rocket is at {2}, so it is not chosen.", "« {0} » ajouté. Il est sur {1} mais la fusée est à {2} : non choisi.");
            t("and chosen for this rocket.", "et choisi pour cette fusée.");
            t("{0} · {1} from the pad", "{0} · à {1} du pas de tir");
            t("{0}, bearing {1}°", "{0}, cap {1}°");

            // Place file and store
            t("the name must be 1 to {0} characters", "le nom doit avoir de 1 à {0} caractères");
            t("a place with this name already exists", "un lieu porte déjà ce nom");
            t("latitude must be between -90 and 90", "la latitude doit être entre -90 et 90");
            t("longitude must be between -180 and 180", "la longitude doit être entre -180 et 180");
            t("the place is not on the vessel's body", "le lieu n'est pas sur le corps du vaisseau");
            t("the place is under the sea", "le lieu est sous la mer");
            t("no such place", "lieu inconnu");
            t("a built-in place cannot be deleted", "un lieu de série ne peut pas être supprimé");
            t("the place could not be removed", "impossible de supprimer le lieu");
            t("no place given", "aucun lieu donné");
            t("a built-in place cannot be added", "un lieu de série ne peut pas être ajouté");
            t("the place has no body", "le lieu n'a pas de corps");
            t("a built-in place cannot be renamed", "un lieu de série ne peut pas être renommé");
            t("The places file could not be read, so changes are not saved: {0}", "Fichier des lieux illisible : les changements ne sont pas enregistrés : {0}");
            t("The places file is damaged and could not be moved aside, so changes are not saved.", "Fichier des lieux abîmé et impossible à mettre de côté : les changements ne sont pas enregistrés.");
            t("The places could not be saved: {0}", "Impossible d'enregistrer les lieux : {0}");
            t("entries were dropped", "des entrées ont été ignorées");

            // Vessel and place reads, pickers
            t("the active vessel has no body", "le vaisseau actif n'a pas de corps");
            t("the vessel's position is unusable ({0}, {1})", "position du vaisseau inutilisable ({0}, {1})");
            t("the active vessel has no id", "le vaisseau actif n'a pas d'identifiant");
            t("no body named '{0}'", "aucun corps nommé « {0} »");
            t("Map picking is not available.", "Choix sur la carte indisponible.");
            t("View picking failed: {0}", "Le choix en vue a échoué : {0}");
            t("View picking failed: no camera found.", "Le choix en vue a échoué : aucune caméra.");
            t("View picking needs an active vessel.", "Le choix en vue demande un vaisseau actif.");
            t("View picking failed: no physics space.", "Le choix en vue a échoué : pas d'espace physique.");
            t("No ground under the cursor.", "Pas de sol sous le curseur.");
            t("View picking gave unusable coordinates.", "Le choix en vue a donné des coordonnées inutilisables.");

            // Pilot phases and status
            t("Idle: no return in progress", "Au repos : aucun retour en cours");
            t("Separation: the stage is released", "Séparation : l'étage est libéré");
            t("Clearance: waiting, no engine lights until every check passes", "Dégagement : attente, aucun moteur avant que tous les contrôles passent");
            t("Flip: turning to the burn attitude", "Retournement : rotation vers l'attitude de poussée");
            t("Boostback: burning towards the place", "Boostback : poussée vers le lieu");
            t("Coast: falling towards the atmosphere", "Croisière : chute vers l'atmosphère");
            t("Entry burn: slowing down before the atmosphere", "Freinage de rentrée : ralentir avant l'atmosphère");
            t("Descent: steering to the place", "Descente : guidage vers le lieu");
            t("Landing burn: stopping on the surface", "Atterrissage : arrêt sur la surface");
            t("Aborted", "Abandonné");
            t("Failed", "Échec");
            t("Forward burn: pushing the stage on towards the place", "Poussée en avant : l'étage vers le lieu");
            t("Aborted during {0}", "Abandonné pendant : {0}");
            t("Failed during {0}: {1}", "Échec pendant : {0} : {1}");
            t("(diverting)", "(déroutement)");
            t("{0} (diverting)", "{0} (déroutement)");
            t("aborted during {0} (abort requested)", "abandonné pendant : {0} (à la demande)");
            t("separation done, waiting for clearance", "séparation faite, attente du dégagement");
            t("clearance passed, flipping", "dégagement réussi, retournement");
            t("no clearance", "pas de dégagement");
            t("failed: no clearance (waited {0} s, no engine lit)", "échec : pas de dégagement (après {0} s, aucun moteur allumé)");
            t("boostback ended with a predicted miss of {0} m", "boostback fini avec un écart prévu de {0} m");
            t("burn done, coasting", "poussée finie, croisière");
            t("boostback timeout", "boostback trop long");
            t("failed: boostback timeout after {0} s", "échec : boostback trop long ({0} s)");
            t("entry burn done, descending", "freinage de rentrée fini, descente");
            t("entry burn timeout", "freinage de rentrée trop long");
            t("failed: entry burn timeout after {0} s", "échec : freinage de rentrée trop long ({0} s)");
            t("landing burn lit at {0} m", "poussée d'atterrissage allumée à {0} m");
            t("landing burn altitude reached but no engine can light", "altitude d'atterrissage atteinte mais aucun moteur ne peut s'allumer");
            t("descent timeout", "descente trop longue");
            t("failed: descent timeout after {0} s", "échec : descente trop longue ({0} s)");
            t("landing burn timeout", "poussée d'atterrissage trop longue");
            t("failed: landing burn timeout after {0} s", "échec : poussée d'atterrissage trop longue ({0} s)");
            t("landed (after a divert)", "posé (après déroutement)");
            t("flip done, no burn needed, coasting", "retournement fait, aucune poussée, croisière");
            t("flip done, forward burn", "retournement fait, poussée en avant");
            t("flip done, boostback burn", "retournement fait, boostback");
            t("flip timeout", "retournement trop long");
            t("failed: flip timeout after {0} s", "échec : retournement trop long ({0} s)");
            t("entry burn lit at {0} m", "freinage de rentrée allumé à {0} m");
            t("entry burn window open but no engine can light", "fenêtre du freinage ouverte mais aucun moteur ne peut s'allumer");
            t("interface reached, descending", "entrée dans l'atmosphère, descente");
            t("coast timeout", "croisière trop longue");
            t("failed: coast timeout after {0} s", "échec : croisière trop longue ({0} s)");
            t("heat {0} over its limit {1}", "chaleur {0} au-delà de la limite {1}");
            t("divert: the margin to the place ran out in {0}", "déroutement : plus de marge pour le lieu ({0})");
            t("the margin ran out in {0} and no divert is possible, keeping the course", "plus de marge ({0}) et aucun déroutement possible, cap gardé");
            t("warning: {0}", "attention : {0}");

            // Land hand-over
            t("Handed to Land: its entry guidance steers the stage to the place", "Relais à Atterrir : son guidage de rentrée mène l'étage au lieu");
            t("Land stopped without landing", "Atterrir s'est arrêté sans poser l'étage");
            t("Land: entry guidance steering to the place", "Atterrir : guidage de rentrée vers le lieu");
            t("Land: heat guard on, engines against the airflow", "Atterrir : protection thermique, moteurs face au flux");
            t("Land: landing burn onto the place", "Atterrir : poussée vers le lieu");
            t("Land: final descent", "Atterrir : descente finale");
            t("Landed (flown by Land)", "Posé (par Atterrir)");
            t("Land stopped: {0}", "Atterrir arrêté : {0}");
            t("the Land pilot is not available", "le pilote d'atterrissage est indisponible");
            t("the Land pilot is already running: stop it first", "le pilote d'atterrissage tourne déjà : arrêtez-le d'abord");
            t("there is no vessel to hand over", "aucun vaisseau à passer");
            t("the vessel is already on the ground", "le vaisseau est déjà au sol");
            t("the vessel's body is not known", "corps du vaisseau inconnu");
            t("the engines give no thrust figure (no engine, or the game has not read them yet): Land's landing burn could not size its throttle",
              "les moteurs ne donnent pas de poussée (aucun moteur, ou pas encore lus) : la poussée d'atterrissage ne peut pas être réglée");
            t("the place is not a valid latitude and longitude", "le lieu n'a pas une latitude et une longitude valides");
            t("{0} has no atmosphere: Land's entry guidance and steered landing burn are for a body with air. Land it with the Land tab",
              "{0} n'a pas d'atmosphère : ce guidage est fait pour un corps avec de l'air. Posez-le avec l'onglet Atterrir");
            t("the periapsis is not known", "périapside inconnu");
            t("the coast no longer comes down (periapsis {0} km above the surface)", "la trajectoire ne redescend plus (périapside à {0} km)");
            t("Redux's impact prediction settings: {0}", "réglages de prédiction d'impact de Redux : {0}");
            t("only {0} m/s of Δv left for a landing the budget counted at {1} m/s", "il reste {0} m/s de Δv pour un atterrissage compté à {1} m/s");
            t("the game has no Δv figure", "le jeu ne donne pas de Δv");
            t("Return: Land's entry guidance needs Redux's impact prediction. {0}", "Retour : le guidage de rentrée demande la prédiction d'impact de Redux. {0}");
            t("no engine is lit and none can be lit for the landing burn: {0}", "aucun moteur allumé ni allumable pour atterrir : {0}");
            t("Land failed to start ({0}: {1})", "Atterrir n'a pas démarré ({0} : {1})");
            t("Land refused to start: {0}", "Atterrir a refusé de démarrer : {0}");
            t("handed to Land", "relais à Atterrir");
            t("the engines were still starting after {0} s", "les moteurs démarraient encore après {0} s");
            t("Land is in {0}", "Atterrir est en : {0}");
            t("the Land pilot is gone", "le pilote d'atterrissage a disparu");

            // Start rules and budget
            t("can start", "peut démarrer");
            t("Return: there is no vessel to fly.", "Retour : aucun vaisseau à piloter.");
            t("Return: the vessel is not the active one. Switch to the booster first.", "Retour : ce n'est pas le vaisseau actif. Passez d'abord sur le booster.");
            t("Return: the vessel is on the ground or on the water. A Return flies a booster that is in the air.",
              "Retour : le vaisseau est au sol ou sur l'eau. Le retour pilote un booster en l'air.");
            t("Return: the time warp is on rails (or the vessel is not loaded). Stop the warp and let the vessel load first.",
              "Retour : warp sur rails (ou vaisseau non chargé). Arrêtez le warp et laissez charger.");
            t("Return: the game is paused.", "Retour : le jeu est en pause.");
            t("Return: the vessel has no powered command source (a command module with electric charge and crew if it needs them). Nothing can steer or throttle it.",
              "Retour : le vaisseau n'a aucune commande alimentée (module avec électricité et équipage s'il en faut). Rien ne peut le piloter.");
            t("Return: the vessel's body is not known yet.", "Retour : corps du vaisseau pas encore connu.");
            t("Return: no return place is chosen for this vessel. Choose one in the Return tab (return points) first.",
              "Retour : aucun lieu de retour choisi. Choisissez-en un dans l'onglet Retour.");
            t("Return: the vessel has no engine.", "Retour : le vaisseau n'a pas de moteur.");
            t("Return: bad start parameters: {0}", "Retour : paramètres de départ non valides : {0}");
            t("Return: {0} is not known (not a number). Wait a moment and try again.", "Retour : {0} inconnu. Attendez un instant et réessayez.");
            t("Return: the vessel is only {0} m above the ground (minimum {1} m). Too low for a return: use the Land tab.",
              "Retour : le vaisseau n'est qu'à {0} m du sol (minimum {1} m). Trop bas : utilisez l'onglet Atterrir.");
            t("Return: the vessel is {0} km above the ground (maximum {1} km). It is not on a booster's trajectory.",
              "Retour : le vaisseau est à {0} km du sol (maximum {1} km). Ce n'est pas une trajectoire de booster.");
            t("Return: the vessel moves at {0} m/s over the ground (maximum {1} m/s).", "Retour : le vaisseau va à {0} m/s par rapport au sol (maximum {1} m/s).");
            t("Return: the vessel is not on a coast that comes down: its periapsis is {0} km above the surface of {1}. A Return flies a booster on a suborbital trajectory.",
              "Retour : la trajectoire ne redescend pas (périapside à {0} km de {1}). Le retour pilote un booster en vol suborbital.");
            t("Return: no propellant left ({0} m/s of Δv, minimum {1} m/s).", "Retour : plus d'ergols ({0} m/s de Δv, minimum {1} m/s).");
            t("the periapsis", "le périapside");
            t("the altitude", "l'altitude");
            t("above the atmosphere ({0} km, it ends at {1} km): the Return coasts first", "au-dessus de l'atmosphère ({0} km, elle finit à {1} km) : croisière d'abord");
            t("the surface speed", "la vitesse sol");
            t("the game has no Δv figure yet; the budget check will decide", "pas encore de Δv du jeu ; le budget décidera");
            t("a Return is already running", "un retour est déjà en cours");
            t("Return: the chosen place ({0}) is on {1}, the vessel is at {2}.", "Retour : le lieu choisi ({0}) est sur {1}, le vaisseau est à {2}.");
            t("Return: the game has no delta-v figure for the vessel yet. Wait a moment and try again.", "Retour : pas encore de Δv du jeu. Attendez un instant et réessayez.");
            t("Return: {0}", "Retour : {0}");
            t("heat is not judged by the Return: Land's heat guard handles the entry", "la chaleur n'est pas jugée par le retour : la protection d'Atterrir s'en charge");
            t("Return: the budget is not feasible.", "Retour : budget insuffisant.");
            t("Return: the engines cannot fly the burn: {0}", "Retour : les moteurs ne peuvent pas faire la poussée : {0}");
            t("No budget input.", "Aucune donnée de budget.");
            t("{0} short by {1} m/s (need {2}, have {3})", "{0} : il manque {1} m/s (besoin {2}, disponible {3})");
            t("TWR {0} below {1} at landing", "TWR {0} sous {1} à l'atterrissage");
            t("no control source", "aucune commande");
            t("no recovery computer", "pas d'ordinateur de récupération");
            t("invalid heat numbers (peak or limit)", "valeurs de chaleur non valides");
            t("heat {0} % over the {1} % limit", "chaleur {0} % au-delà de la limite {1} %");
            t("boostback {0}", "boostback {0}");
            t("entry burn {0}", "freinage de rentrée {0}");
            t("landing burn {0}", "atterrissage {0}");

            // Return case, solver
            t("The place is {0} km behind the impact point: flip and boost back.", "Le lieu est à {0} km derrière le point d'impact : retournement et boostback.");
            t("The place is {0} km beyond the impact point (more than {1} km): short forward burn, no reversal.",
              "Le lieu est à {0} km au-delà du point d'impact (plus de {1} km) : courte poussée en avant, sans retournement.");
            t("The place is {0} km {1} the impact point (within {2} km): no boostback, entry burn, steering and landing burn only.",
              "Le lieu est à {0} km du point d'impact (moins de {2} km) : pas de boostback, seulement freinage, guidage et atterrissage.");
            t("Cross-track {0} km {1} (limit {2} km): a lateral correction is needed.", "Écart latéral {0} km (limite {2} km) : correction nécessaire.");
            t("Return case settings are not valid numbers.", "Réglages de retour non valides.");
            t("The offset to the place is not a valid number.", "La distance au lieu n'est pas un nombre valide.");
            t("the coast does not come down to the surface (no impact point): a Return needs a suborbital trajectory.",
              "la trajectoire ne redescend pas (aucun point d'impact) : il faut un vol suborbital.");
            t("the flight has no ground track to measure the place against (the vessel hardly moves over the ground).",
              "pas de trace au sol pour mesurer le lieu (le vaisseau avance à peine).");
            t("the boostback needs the vessel to be moving over the ground.", "le boostback demande un vaisseau qui avance au-dessus du sol.");
            t("no boostback burn reaches the place from here.", "aucun boostback n'atteint le lieu d'ici.");
            t("the impact model failed: {0}", "le modèle d'impact a échoué : {0}");
            t("no body to compute the impact on", "aucun corps pour calculer l'impact");

            // Gate and clearance
            t("open: {0}", "ouverte : {0}");
            t("shut: {0}", "fermée : {0}");
            t("the clearance read failed", "lecture du dégagement ratée");
            t("the clearance read is not fresh ({0})", "lecture du dégagement trop ancienne ({0})");
            t("{0} s old", "{0} s");
            t("age unknown", "âge inconnu");
            t("the engines point {0} deg away from the planned plume (attitude or frame not as expected)",
              "les moteurs pointent à {0}° du jet prévu (attitude ou repère inattendus)");
            t("nothing nearby", "rien à proximité");
            t("the burn direction moved {0} since the clearance was read", "la direction de poussée a bougé ({0}) depuis le contrôle");
            t("{0} deg", "{0}°");
            t("by an unknown angle", "d'un angle inconnu");
            t("the clearance was not evaluated", "dégagement non évalué");
            t("the clearance input is not valid: {0}", "données de dégagement non valides : {0}");
            t("bad numbers", "nombres non valides");
            t("every clearance check passes", "tous les contrôles de dégagement passent");
            t("a clearance check fails", "un contrôle de dégagement échoue");
            t("the clearance read is not fresh", "lecture du dégagement trop ancienne");
            t("the stage is far enough and not on a collision path (no burn ahead)", "l'étage est assez loin et pas sur une trajectoire de collision");
            t("the distance or path check fails", "le contrôle de distance ou de trajectoire échoue");
            t("CLEAR", "DÉGAGÉ");
            t("NOT CLEAR: {0}", "PAS DÉGAGÉ : {0}");
            t("BAD INPUT: {0}", "DONNÉES NON VALIDES : {0}");
            t("upper stage too close: {0} m, minimum {1} m", "étage supérieur trop près : {0} m, minimum {1} m");
            t("upper stage inside the plume cone now: {0} deg off the plume axis (half angle {1}), {2} m away (range {3} m)",
              "étage supérieur dans le jet : {0}° de l'axe (demi-angle {1}), à {2} m (portée {3} m)");
            t("upper stage would be inside the plume cone at ignition (t+{0} s): {1} deg off the plume axis (half angle {2}), {3} m away (range {4} m)",
              "étage supérieur dans le jet à l'allumage (t+{0} s) : {1}° de l'axe (demi-angle {2}), à {3} m (portée {4} m)");
            t("predicted path comes within {0} m of the upper stage at t+{1} s, keep-out radius {2} m",
              "la trajectoire passe à {0} m de l'étage supérieur à t+{1} s, rayon interdit {2} m");
            t("upper stage position is not a finite vector", "position de l'étage supérieur non valide");
            t("upper stage velocity is not a finite vector", "vitesse de l'étage supérieur non valide");
            t("the numbers overflow (values too large)", "dépassement numérique");
            t("no upper stage to clear: {0}", "aucun étage supérieur à éviter : {0}");
            t("READ FAILED: {0}", "LECTURE RATÉE : {0}");
            t("no vessel to read", "aucun vaisseau à lire");
            t("{0} vessel(s) could not be measured: the clearance cannot be judged", "{0} vaisseau(x) non mesurables : dégagement impossible à juger");
            t("a vessel is missing", "un vaisseau manque");
            t("the relative position or velocity is not a finite number", "position ou vitesse relative non valide");
            t("the plume direction is unknown: {0}", "direction du jet inconnue : {0}");
            t("the booster's body has no celestial frame", "le corps du booster n'a pas de repère");
            t("the vessel has no engine info", "aucune donnée moteur");
            t("no engine has a thrust direction yet", "aucune direction de poussée connue");
            t("{0} active engine(s)", "{0} moteur(s) actif(s)");
            t("{0} engine(s) (none lit)", "{0} moteur(s) (aucun allumé)");
            t("the thrust direction is not usable", "direction de poussée inutilisable");
            t("no other vessel in the universe", "aucun autre vaisseau");
            t("no vessel (other than debris) within {0} m", "aucun vaisseau (hors débris) à moins de {0} m");
            t("clearance read failed: {0}", "lecture du dégagement ratée : {0}");
            t("no read", "aucune lecture");
            t("no other vessel nearby", "aucun autre vaisseau proche");
            t("the clearance could not be evaluated", "dégagement impossible à évaluer");
            t("every check passes", "tous les contrôles passent");
            t("waiting for the burn solution (its direction is what the clearance needs)", "attente du calcul de poussée (sa direction est nécessaire)");
            t("Return coast complete: Land was not started. Throttle 0, SAS on retrograde.", "Croisière terminée : Atterrir non lancé. Gaz à 0, SAS en rétrograde.");
            t("Not started: {0}", "Non démarré : {0}");
            t("a reset stopped the Return ({0})", "une réinitialisation a arrêté le retour ({0})");
            t("the player aborted", "abandon par le joueur");
            t("internal error while reading the game ({0}: {1})", "erreur interne à la lecture du jeu ({0} : {1})");
            t("the boostback phase has no burn", "la phase de boostback n'a pas de poussée");
            t("not in the boostback phase", "pas en phase de boostback");

            // Engine service
            t("no engine", "aucun moteur");
            t("no such engine on the vessel", "moteur introuvable");
            t("already off", "déjà éteint");
            t("already stopping", "extinction en cours");
            t("the engine cannot be shut down (allowShutdown is false, a solid motor?)", "le moteur ne peut pas être coupé (propergol solide ?)");
            t("already lit", "déjà allumé");
            t("already starting", "allumage en cours");
            t("cut for good (allowRestart is false)", "coupé définitivement (pas de rallumage)");
            t("no usable engine", "aucun moteur utilisable");
            t("{0}no usable engine", "{0}aucun moteur utilisable");
            t("cannot light {0}: no ignition left", "impossible d'allumer {0} : plus d'allumage");
            t("wait {0} s for the propellant to settle ({1} of {2} s) before lighting {3}", "attendre {0} s que les ergols se tassent ({1} sur {2} s) avant d'allumer {3}");
            t("can light now", "allumage possible");
            t("no burn planned", "aucune poussée prévue");
            t("{0} burn(s) possible, {1} ignition(s) needed, {2} left", "{0} poussée(s) possibles, {1} allumage(s) nécessaires, {2} restant(s)");
            t("must stay lit: cutting it would make the plan fail ({0})", "doit rester allumé : le couper ferait échouer le plan ({0})");
        }
    }
}
