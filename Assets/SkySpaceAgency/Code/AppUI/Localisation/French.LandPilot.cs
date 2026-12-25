namespace SkySpaceAgency.AppUI.Localisation
{
    static partial class FrenchTable
    {
        // What the Land pilot says: refusals, warnings, status and plan lines.
        static void LandPilot(Add t)
        {
            // Gear states
            t("{0} Extended", "{0} sortis");
            t("{0} Retracted", "{0} rentrés");
            t("{0} Extending", "{0} en sortie");
            t("{0} Retracting", "{0} en rentrée");
            t("{0} Broken", "{0} cassés");
            t("{0} Extended, {1} Retracted", "{0} sortis, {1} rentrés");

            // Descent context and start refusals
            t("Cannot read the game state for the descent ({0}: {1}).", "Impossible de lire l'état du jeu pour la descente ({0} : {1}).");
            t("Cannot read the game state for precision landing ({0}: {1}).", "Impossible de lire l'état du jeu pour l'atterrissage de précision ({0} : {1}).");
            t("Cannot read the game state for the reentry ({0}: {1}).", "Impossible de lire l'état du jeu pour la rentrée ({0} : {1}).");
            t("No active vessel.", "Aucun vaisseau actif.");
            t("The vessel has no reference body.", "Le vaisseau n'a pas de corps de référence.");
            t("The vessel's position or velocity is not available.", "La position ou la vitesse du vaisseau n'est pas disponible.");
            t("No engine thrust available.", "Aucune poussée disponible.");
            t("The vessel's mass is not available.", "La masse du vaisseau n'est pas disponible.");
            t("The vessel's stages: {0}", "Étages du vaisseau : {0}");
            t("The vessel's parts are not available.", "Les pièces du vaisseau ne sont pas disponibles.");
            t("Cannot read the vessel's drag (no drag data on its parts, or the vessel is not moving).",
              "Impossible de lire la traînée du vaisseau (pas de données sur ses pièces, ou il ne bouge pas).");
            t("The vessel's drag area is zero.", "La surface de traînée du vaisseau est nulle.");
            t("The vessel has no orbit.", "Le vaisseau n'a pas d'orbite.");
            t("Touch Down refused: the active engines cannot lift this vessel against gravity here.",
              "Toucher refusé : les moteurs actifs ne peuvent pas soulever ce vaisseau ici.");
            t("Touch Down refused: at {0} m/s and {1} m even full thrust cannot stop before the ground. Use Brake, which plans the descent.",
              "Toucher refusé : à {0} m/s et {1} m, même à pleine poussée le vaisseau ne peut pas s'arrêter avant le sol. Utilisez Freinage, qui planifie la descente.");
            t("Already landed.", "Déjà posé.");
            t("Not on a collision course yet: deorbit first, then start the landing with stage {0}.",
              "Pas encore sur une trajectoire de collision : désorbitez d'abord, puis lancez l'atterrissage avec l'étage {0}.");
            t("Lower stage dropped at once: the drop height ({0} km) is above the current altitude ({1} km).",
              "Étage du bas largué tout de suite : l'altitude de largage ({0} km) est au-dessus de l'altitude actuelle ({1} km).");
            t("Land with stage {0}: on {1} the staged plan has no drag model. Deorbit first, then start it on a collision course inside the atmosphere.",
              "Se poser avec l'étage {0} : sur {1}, le plan par étages n'a pas de modèle de traînée. Désorbitez d'abord, puis lancez-le sur une trajectoire de collision dans l'atmosphère.");
            t("Descent: {0} m/s, total {1} m/s", "Descente : {0} m/s, total {1} m/s");
            t("Descent: {0} m/s, total {1} m/s, predicted heating {2} % ({3})", "Descente : {0} m/s, total {1} m/s, échauffement prévu {2} % ({3})");
            t("Deorbit: {0}", "Désorbitation : {0}");
            t("Pre-brake: {0}", "Pré-freinage : {0}");
            t("plan pre-brake", "plan de pré-freinage");
            t("after the deorbit", "après la désorbitation");
            t("Reentry plan after the deorbit refused: {0} The heat guard watches the descent.",
              "Plan de rentrée refusé après la désorbitation : {0} La protection thermique surveille la descente.");
            t("{0} The landing goes on from the trajectory reached.", "{0} L'atterrissage continue depuis la trajectoire atteinte.");
            t("Heat guard is using the landing's Δv reserve: {0} m/s left for a {1} m/s brake.",
              "La protection thermique entame la réserve de Δv : il reste {0} m/s pour un freinage de {1} m/s.");
            t("Overheating: the engine {0} at {1} % of its max temperature, cannot slow down enough.",
              "Surchauffe : le moteur {0} à {1} % de sa température max, impossible de ralentir assez.");
            t("Heat guard: no thrust left to slow down.", "Protection thermique : plus de poussée pour ralentir.");

            // Brake feasibility, stages, parachutes
            t("No active engine: stage or activate your engines first.", "Aucun moteur actif : déclenchez un étage ou activez vos moteurs.");
            t("Cannot stop before the ground with the current thrust.", "Impossible de s'arrêter avant le sol avec la poussée actuelle.");
            t("Δv unknown: check your fuel.", "Δv inconnu : vérifiez le carburant.");
            t("Local TWR {0}: too low to stop safely.", "TWR local {0} : trop faible pour s'arrêter en sécurité.");
            t("Δv {0} m/s for ~{1} m/s needed.", "Δv {0} m/s pour ~{1} m/s nécessaires.");
            t("The chosen stage is not on the vessel any more: choose it again.", "L'étage choisi n'est plus sur le vaisseau : rechoisissez-le.");
            t("Stage {0} has no engine: choose a stage that can brake.", "L'étage {0} n'a pas de moteur : choisissez un étage capable de freiner.");
            t("No atmosphere here: parachute landing needs one.", "Pas d'atmosphère ici : l'atterrissage sous parachutes en demande une.");
            t("No parachute on this vessel.", "Aucun parachute sur ce vaisseau.");
            t("Trajectory stays above the atmosphere: deorbit first.", "La trajectoire reste au-dessus de l'atmosphère : désorbitez d'abord.");
            t("Too fast under canopy", "Trop rapide sous voile");
            t("No parachute left", "Plus de parachute");
            t("A staged plan needs at least two stages.", "Un plan par étages demande au moins deux étages.");
            t("Stage {0} alone cannot brake from {1} m/s: it has {2} m/s.", "L'étage {0} seul ne peut pas freiner depuis {1} m/s : il a {2} m/s.");
            t("Stage {0} alone cannot stop {1} m above the ground after the drop: its thrust is too low.",
              "L'étage {0} seul ne peut pas s'arrêter à {1} m du sol après le largage : sa poussée est trop faible.");
            t("The game gives no Δv data for this vessel.", "Le jeu ne donne aucune donnée de Δv pour ce vaisseau.");
            t("The game's Δv data is not ready yet: try again in a moment.", "Les données de Δv du jeu ne sont pas prêtes : réessayez dans un instant.");
            t("The vessel's staging is not available.", "La séquence d'étagement du vaisseau n'est pas disponible.");
            t("The lower stage is dropped now.", "L'étage du bas est largué maintenant.");
            t("Braking now.", "Freinage maintenant.");
            t("Staged landing no longer works: {0}", "L'atterrissage par étages n'est plus possible : {0}");
            t("Lower stage not dropped ({0}): landing on the current stage. Stage manually if needed.",
              "Étage du bas non largué ({0}) : atterrissage avec l'étage actuel. Larguez à la main si besoin.");
            t("Lower stage not dropped: {0}. Landing on the current stage: stage manually if needed.",
              "Étage du bas non largué : {0}. Atterrissage avec l'étage actuel : larguez à la main si besoin.");
            t("Staged landing stopped: {0}.", "Atterrissage par étages arrêté : {0}.");
            t("Cannot tell what dropping the lower stage would drop ({0}).", "Impossible de savoir ce que larguerait l'étage du bas ({0}).");
            t("No stage left to drop: choose the current stage.", "Plus d'étage à larguer : choisissez l'étage actuel.");
            t("Stage {0} cannot be dropped: it would drop {1}. Choose another landing stage.",
              "L'étage {0} ne peut pas être largué : il emporterait {1}. Choisissez un autre étage d'atterrissage.");
            t("cannot read the next stage ({0})", "impossible de lire l'étage suivant ({0})");
            t("no stage left to drop", "plus d'étage à larguer");
            t("the next stage would drop {0}", "l'étage suivant larguerait {0}");
            t("the stages changed while cutting the throttle (activation {0} -> {1})", "les étages ont changé pendant la coupure des gaz (activation {0} -> {1})");
            t("engines still giving {0} m/s² after {1} s at throttle 0", "les moteurs donnent encore {0} m/s² après {1} s à 0 % de gaz");
            t("to light the next engines", "pour allumer les moteurs suivants");
            t("the stage after the drop gives no thrust ({0}). Take the controls", "l'étage après le largage ne pousse pas ({0}). Reprenez les commandes");
            t("stage dry", "étage vide");
            t("drop height reached", "altitude de largage atteinte");
            t("the vessel's parts or stages are not available", "les pièces ou les étages du vaisseau ne sont pas disponibles");
            t("a docking port", "un port d'amarrage");
            t("a parachute", "un parachute");
            t("the command part", "la pièce de commande");
            t("landing legs", "les pieds d'atterrissage");

            // Precision, deorbit, plane change
            t("The vessel is above a pole: the longitude cannot be calibrated.", "Le vaisseau est au-dessus d'un pôle : la longitude ne peut pas être calibrée.");
            t("The game did not return the vessel's latitude/longitude.", "Le jeu n'a pas donné la latitude et la longitude du vaisseau.");
            t("Latitude check failed (game {0}°, frame {1}°): the body's rotation axis is not the frame's z axis.",
              "Contrôle de latitude raté (jeu {0}°, repère {1}°) : l'axe de rotation du corps n'est pas l'axe z du repère.");
            t("Latitude check failed (moved {0}° for {1}°): the body's rotation axis is flipped or is not the frame's z axis.",
              "Contrôle de latitude raté ({0}° au lieu de {1}°) : l'axe de rotation est inversé ou n'est pas l'axe z du repère.");
            t("Longitude check failed (moved {0}° for {1}°): the body's rotation axis is not the frame's z axis.",
              "Contrôle de longitude raté ({0}° au lieu de {1}°) : l'axe de rotation du corps n'est pas l'axe z du repère.");
            t("The target latitude/longitude is not valid.", "La latitude ou la longitude de la cible n'est pas valide.");
            t("The terrain at the target is not available.", "Le relief de la cible n'est pas disponible.");
            t("Rotation direction measurements disagree: measuring again, press Land again in a few seconds.",
              "Les mesures du sens de rotation ne concordent pas : nouvelle mesure, relancez Atterrir dans quelques secondes.");
            t("The body's rotation could not be measured (no valid reading).", "La rotation du corps n'a pas pu être mesurée (aucune lecture valide).");
            t("The body's rotation could not be measured (longitude moved {0}° in {1} s, expected {2}°).",
              "La rotation du corps n'a pas pu être mesurée (longitude : {0}° en {1} s, attendu {2}°).");
            t("The body's rotation could not be measured ({0}: {1}).", "La rotation du corps n'a pas pu être mesurée ({0} : {1}).");
            t("Precision landing: {0}", "Atterrissage de précision : {0}");
            t("{0} (precision landing, all phases)", "{0} (atterrissage de précision, toutes phases)");
            t("Precision: {0}", "Précision : {0}");
            t("{0}: planned in {1} - {2}", "{0} : prévu dans {1} - {2}");
            t("{0}: planned in {1}", "{0} : prévu dans {1}");
            t("{0}: not needed", "{0} : inutile");
            t("orbit preparation", "préparation de l'orbite");
            t("plane change", "changement de plan");
            t("mid-course correction", "correction à mi-course");
            t("Orbit preparation", "Préparation de l'orbite");
            t("Precision landing: the body's rotation sign is not calibrated any more.",
              "Atterrissage de précision : le sens de rotation du corps n'est plus calibré.");
            t("Plane change: {0}", "Changement de plan : {0}");
            t("Predicted Distance", "Distance prévue");
            t("Predicted Distance (at the interface)", "Distance prévue (à l'entrée)");
            t("Distance to Target", "Distance à la cible");
            t("Periapsis above 100 km: lower the orbit first (Orbit tab).", "Périapside au-dessus de 100 km : abaissez d'abord l'orbite (onglet Orbite).");
            t("Orbit not closed: capture into orbit first.", "Orbite non fermée : capturez-vous d'abord.");
            t("The orbit hits the ground: raise the periapsis first (Orbit tab).", "L'orbite touche le sol : relevez d'abord le périapside (onglet Orbite).");
            t("Orbit too low for a safe precision approach (Pe {0} km, terrain up to {1} km): raise it with the Orbit tab.",
              "Orbite trop basse pour une approche de précision sûre (Pé {0} km, relief jusqu'à {1} km) : relevez-la avec l'onglet Orbite.");
            t("Orbit too low for a safe precision approach (Pe {0} km, terrain not read, {1} km minimum): raise it with the Orbit tab.",
              "Orbite trop basse pour une approche de précision sûre (Pé {0} km, relief non lu, {1} km minimum) : relevez-la avec l'onglet Orbite.");
            t("The thrust cannot hold the vessel up on this body.", "La poussée ne suffit pas à soutenir le vaisseau sur ce corps.");
            t("Max Steering Angle is 0°: the terminal guidance cannot steer toward the target.",
              "L'angle de guidage max est à 0° : le guidage final ne peut pas viser la cible.");
            t("Stage 1 has {0} m/s for the {1} m/s (+10 %) of burns before the braking (orbit preparation, plane change, deorbit, correction): choose another landing stage.",
              "L'étage 1 a {0} m/s pour les {1} m/s (+10 %) de poussées avant le freinage (préparation, plan, désorbitation, correction) : choisissez un autre étage.");
            t("Braking ends below the hand-over height: the approach to the target will be short.",
              "Le freinage finit sous l'altitude de relais : l'approche de la cible sera courte.");
            t("Target out of reach: landing as close as possible ({0} m away).", "Cible hors d'atteinte : atterrissage au plus près (à {0} m).");
            t("Target out of reach: landing about {0} m from it", "Cible hors d'atteinte : atterrissage à environ {0} m");
            t("Landed {0} m from the target.", "Posé à {0} m de la cible.");
            t("Target on a {0}° slope.", "Cible sur une pente de {0}°.");
            t("Course correction skipped: {0}.", "Correction de trajectoire sautée : {0}.");
            t("Precision landing aborted: {0}. Landing without target.", "Atterrissage de précision abandonné : {0}. Atterrissage sans cible.");
            t("unknown reason", "raison inconnue");
            t("Precision would cost {0} % Δv (limit {1} %): land without a target, or pick a closer target.",
              "La précision coûterait {0} % de Δv en plus (limite {1} %) : atterrissez sans cible ou choisissez-en une plus proche.");
            t("no landing without target to compare with: {0}", "pas d'atterrissage sans cible pour comparer : {0}");
            t("no precision landing: {0}", "pas d'atterrissage de précision : {0}");
            t("no baseline Δv", "pas de Δv de référence");
            t("precision costs {0} % more than the landing without target (limit {1} %)",
              "la précision coûte {0} % de plus que l'atterrissage sans cible (limite {1} %)");
            t("Δv: landing {0} m/s (no target {1}, {2} %), plane change {3} m/s, orbit preparation {4} m/s",
              "Δv : atterrissage {0} m/s (sans cible {1}, {2} %), changement de plan {3} m/s, préparation {4} m/s");
            t("Invalid guidance input: target dropped, thrust straight up", "Guidage impossible : cible abandonnée, poussée verticale");
            t("Thrust too low to land (max accel {0} m/s² vs gravity {1} m/s²): target dropped, full thrust up",
              "Poussée trop faible pour se poser (accélération max {0} m/s², gravité {1} m/s²) : cible abandonnée, pleine poussée vers le haut");
            t("Cannot stop before the ground with the lateral demand: target dropped, braking first",
              "Impossible de s'arrêter avec la demande latérale : cible abandonnée, freinage d'abord");
            t("Escape trajectory: no landing on this body", "Trajectoire d'évasion : pas d'atterrissage sur ce corps");
            t("No deorbit time converges on the target (closest {0} m along the track)",
              "Aucun instant de désorbitation ne mène à la cible (au mieux {0} m le long de la trace)");
            t("No deorbit time within one ground-track revolution reaches the target", "Aucune désorbitation n'atteint la cible en une révolution");
            t("No deorbit time within one ground-track revolution stops safely: {0}", "Aucune désorbitation d'une révolution ne s'arrête en sécurité : {0}");
            t("The clipped correction is refused: {0}", "La correction réduite est refusée : {0}");
            t("No correction improves the predicted stop ({0} m from the target)", "Aucune correction n'améliore l'arrêt prévu (à {0} m de la cible)");
            t("No ground track at the stop point (vertical descent)", "Pas de trace au sol au point d'arrêt (descente verticale)");
            t("The target is at the pole of the orbit: no plane change node", "La cible est au pôle de l'orbite : pas de nœud pour changer de plan");
            t("The plane change node is less than {0} s ahead", "Le nœud du changement de plan est à moins de {0} s");
            t("After the plane change: {0}", "Après le changement de plan : {0}");
            t("The plane change does not converge on the target ({0} m across the track)",
              "Le changement de plan ne converge pas sur la cible ({0} m hors de la trace)");
            t("The trajectory does not reach the ground", "La trajectoire n'atteint pas le sol");
            t("Braking now stops below the hand-over altitude ({0} m)", "Freiner maintenant arrête sous l'altitude de relais ({0} m)");
            t("Too late: braking now stops below the safe altitude", "Trop tard : freiner maintenant arrête sous l'altitude sûre");

            // Deorbit, heating and reentry plans
            t("heating not modelled: {0}", "échauffement non modélisé : {0}");
            t("heating not modelled: no vessel behaviour", "échauffement non modélisé : vaisseau non chargé");
            t("heating not modelled: the vessel is not moving", "échauffement non modélisé : le vaisseau ne bouge pas");
            t("No descent to brake on", "Aucune descente à freiner");
            t("No thrust: activate an engine", "Aucune poussée : activez un moteur");
            t("Cannot stop before the ground even braking from the start of the descent",
              "Impossible de s'arrêter avant le sol, même en freinant dès le début de la descente");
            t("No engine among the heated parts: the reentry heating is not judged.", "Aucun moteur parmi les pièces chauffées : l'échauffement de rentrée n'est pas jugé.");
            t("Escape trajectory: lower the orbit first.", "Trajectoire d'évasion : abaissez d'abord l'orbite.");
            t("No entry works.", "Aucune rentrée possible.");
            t("no deorbit", "pas de désorbitation");
            t("Predicted heating {0} % of the max temperature on the engine {1}: already in the air, the heat guard will slow down.",
              "Échauffement prévu de {0} % de la température max sur le moteur {1} : déjà dans l'air, la protection thermique ralentira.");
            t("{0}: {1}, total {2} m/s", "{0} : {1}, total {2} m/s");
            t("{0}: refused ({1})", "{0} : refusé ({1})");
            t("Reentry too hot for the engines ({0} at {1} %, limit {2} %), and the descent after a {3} m/s pre-brake cannot be predicted ({4}).",
              "Rentrée trop chaude pour les moteurs ({0} à {1} %, limite {2} %), et la descente après un pré-freinage de {3} m/s ne peut pas être prédite ({4}).");
            t("{0} (after a {1} m/s pre-brake against the engines' heating: {2})", "{0} (après un pré-freinage de {1} m/s contre l'échauffement des moteurs : {2})");
            t("Reentry too hot for the engines: even braking {0} m/s before the atmosphere, the engine {1} reaches {2} % of its max temperature (limit {3} %).",
              "Rentrée trop chaude pour les moteurs : même en freinant de {0} m/s avant l'atmosphère, le moteur {1} atteint {2} % de sa température max (limite {3} %).");
            t("Stage 1 has {0} m/s for the {1} m/s (+10 %) of the deorbit: choose another landing stage.",
              "L'étage 1 a {0} m/s pour les {1} m/s (+10 %) de la désorbitation : choisissez un autre étage.");
            t("Δv {0} m/s for ~{1} m/s needed ({2}, +10 %).", "Δv {0} m/s pour ~{1} m/s nécessaires ({2}, +10 %).");
            t("Predicted heating {0} % on the engine {1}: above its max temperature, but this campaign's difficulty does not destroy parts by heat.",
              "Échauffement prévu de {0} % sur le moteur {1} : au-dessus de sa température max, mais la difficulté de la campagne ne détruit pas les pièces.");
            t("No mass", "Masse nulle");
            t("No atmosphere", "Pas d'atmosphère");
            t("The burn is in the past", "La poussée est dans le passé");
            t("Skips out of the atmosphere: {0}", "Rebond hors de l'atmosphère : {0}");

            // Reentry return, service module jettison
            t("{0} has no atmosphere.", "{0} n'a pas d'atmosphère.");
            t("Cannot read the capsule's drag (no drag data on its parts, or the vessel is not moving).",
              "Impossible de lire la traînée de la capsule (pas de données, ou elle ne bouge pas).");
            t("The capsule's drag area is zero.", "La surface de traînée de la capsule est nulle.");
            t("The capsule's parachutes have no drag area.", "Les parachutes de la capsule n'ont pas de surface de traînée.");
            t("no usable parachute: {0}", "aucun parachute utilisable : {0}");
            t("The chutes never open (they need air speed {0} and pressure at least {1}); touchdown at {2} m/s",
              "Les parachutes ne s'ouvrent jamais (vitesse {0} et pression d'au moins {1} requises) ; toucher à {2} m/s");
            t("The chutes never fully open before the ground; touchdown at {0} m/s", "Les parachutes ne s'ouvrent jamais en entier avant le sol ; toucher à {0} m/s");
            t("The trajectory does not reach the atmosphere", "La trajectoire n'atteint pas l'atmosphère");
            t("No time to jettison the service module: the interface is {0} s after the burn",
              "Pas le temps de larguer le module de service : l'entrée a lieu {0} s après la poussée");
            t("No prediction at the ends of the drag scale range", "Pas de prédiction aux bornes du coefficient de traînée");
            t("No prediction at drag scale {0}", "Pas de prédiction avec le coefficient {0}");
            t("Suggested reentry drag scale: {0} (current {1})", "Coefficient de traînée proposé : {0} (actuel {1})");
            t("Precision return aborted: {0}. Landing under parachutes without target.", "Retour de précision abandonné : {0}. Descente sous parachutes sans cible.");
            t("Precision return aborted: {0}. The service module is still attached: landing under parachutes without target.",
              "Retour de précision abandonné : {0}. Le module de service est encore attaché : descente sous parachutes sans cible.");
            t("Precision return aborted: the capsule is not the active vessel. Switch to it and land manually.",
              "Retour de précision abandonné : la capsule n'est pas le vaisseau actif. Passez dessus et posez-la à la main.");
            t("No engine to deorbit with.", "Aucun moteur pour désorbiter.");
            t("Parachutes would not open in the model (speed or pressure): precision unavailable.",
              "Les parachutes ne s'ouvriraient pas (vitesse ou pression) : précision indisponible.");
            t("Periapsis {0} km: a precision return starts from an orbit with its periapsis above {1} km (the atmosphere + {2} km).",
              "Périapside {0} km : un retour de précision part d'une orbite dont le périapside est au-dessus de {1} km (atmosphère + {2} km).");
            t("Not enough Δv for the precision return: {0} m/s needed with the margin (plane change, deorbit and correction), {1} m/s left.",
              "Pas assez de Δv pour le retour de précision : {0} m/s nécessaires avec la marge (plan, désorbitation, correction), {1} m/s restants.");
            t("Precision return: {0}", "Retour de précision : {0}");
            t("Deorbit fell short: the orbit does not enter the atmosphere. Precision return stopped.",
              "Désorbitation insuffisante : l'orbite n'entre pas dans l'atmosphère. Retour de précision arrêté.");
            t("the active vessel does not hold the capsule after the jettison", "le vaisseau actif n'a pas la capsule après le largage");
            t("the vessel's parts or staging are not available.", "les pièces ou les étages du vaisseau ne sont pas disponibles.");
            t("cannot read the vessel's staging ({0}: {1}).", "impossible de lire les étages du vaisseau ({0} : {1}).");
            t("the time warp did not stop within {0} s", "le warp ne s'est pas arrêté en {0} s");
            t("stages changed since the plan ({0} stage(s), next {1} -> {2}, next {3})",
              "les étages ont changé depuis le plan ({0} étage(s), suivant {1} -> {2}, suivant {3})");
            t("Service module jettisoned", "Module de service largué");
            t("Service module jettison failed: {0}.", "Échec du largage du module de service : {0}.");
            t("Cannot identify the capsule: {0}", "Impossible d'identifier la capsule : {0}");
            t("the vessel has no parts.", "le vaisseau n'a aucune pièce.");
            t("no parachute on this vessel.", "aucun parachute sur ce vaisseau.");
            t("{0} of the {1} parachutes are on a part that a decoupler separates from the others.",
              "{0} des {1} parachutes sont sur une partie qu'un découpleur sépare des autres.");
            t("Cannot jettison the service module safely: stage it yourself after the deorbit, or reorder the stages.",
              "Largage automatique du module de service risqué : larguez-le vous-même après la désorbitation, ou réordonnez les étages.");
            t("Cannot jettison the service module safely: the heat shield would be dropped with it.",
              "Largage automatique du module de service risqué : le bouclier thermique partirait avec.");
            t("there is no stage left to activate.", "il n'y a plus d'étage à déclencher.");
            t("no decoupler separates the parachutes from the rest of the vessel.", "aucun découpleur ne sépare les parachutes du reste.");
            t("the next stage ({0}) also fires {1} parachute(s).", "l'étage suivant ({0}) déclenche aussi {1} parachute(s).");
            t("the next stage ({0}) also fires {1} docking port(s).", "l'étage suivant ({0}) déclenche aussi {1} port(s) d'amarrage.");
            t("the next stage ({0}) has no decoupler between the capsule and the service module.",
              "l'étage suivant ({0}) n'a pas de découpleur entre la capsule et le module de service.");
            t("the heat shield would be dropped with it.", "le bouclier thermique partirait avec.");

            // Map picking, KSC, entry guidance, boost-back
            t("the game has no home world yet", "le jeu n'a pas encore de monde d'origine");
            t("Boost-back:", "Boostback :");
            t("Boost-back: the vessel is on the ground. A boost-back lands a stage that is already coming back down inside the atmosphere.",
              "Boostback : le vaisseau est au sol. Un boostback pose un étage qui redescend déjà dans l'atmosphère.");
            t("Boost-back: landing with a chosen stage is not available with a boost-back. Choose the current stage.",
              "Boostback : se poser avec un étage choisi n'est pas possible. Choisissez l'étage actuel.");
            t("Boost-back: the vessel is in orbit (its periapsis is above the ground). Atmospheric precision landing from orbit isn't available yet - for now it lands stages that are already coming back down inside the atmosphere.",
              "Boostback : le vaisseau est en orbite (périapside au-dessus du sol). L'atterrissage de précision atmosphérique depuis l'orbite n'existe pas encore ; il pose seulement les étages qui redescendent déjà.");
            t("Boost-back: the vessel is above the atmosphere ({0} km, the atmosphere ends at {1} km). A boost-back starts inside the atmosphere, on a stage coming back down.",
              "Boostback : le vaisseau est au-dessus de l'atmosphère ({0} km, elle finit à {1} km). Un boostback commence dans l'atmosphère, sur un étage qui redescend.");
            t("Boost-back: Redux's impact prediction settings: {0}", "Boostback : réglages de la prédiction d'impact de Redux : {0}");
            t("Needs Redux's impact prediction to assume the current attitude or follow SAS: Settings > Precise Reentry > Assumed attitude > Current attitude (or SAS).",
              "La prédiction d'impact de Redux doit supposer l'attitude actuelle ou suivre le SAS : Settings > Precise Reentry > Assumed attitude > Current attitude (ou SAS).");
            t("Needs Redux's impact prediction turned on in both map and flight view (Settings > Precise Reentry).",
              "La prédiction d'impact de Redux doit être activée sur la carte et en vol (Settings > Precise Reentry).");
            t("The boost-back needs {0} m/s, but only {1} m/s is left.", "Le boostback demande {0} m/s, il n'en reste que {1}.");
            t("The boost-back needs {0} m/s and landing about {1} m/s more, but only {2} m/s is left.",
              "Le boostback demande {0} m/s et l'atterrissage environ {1} m/s de plus, il n'en reste que {2}.");
            t("Boost-back needs the vessel to be moving over the ground.", "Le boostback demande un vaisseau qui avance au-dessus du sol.");
            t("Couldn't find a boost-back burn that reaches the target.", "Aucune poussée de boostback ne mène à la cible.");
            t("Boost-back done", "Boostback terminé");
            t("Burn Left", "Poussée restante");
            t("{0} waiting for the engines' figures", "{0} attente des données des moteurs");
            t("{0} waiting to turn for a {1} m/s burn", "{0} attente avant de tourner pour une poussée de {1} m/s");
            t("{0} turning for a {1} m/s burn ({2}° to go)", "{0} rotation pour une poussée de {1} m/s (encore {2}°)");
            t("{0} held: the gate is shut, {1} m/s to go", "{0} retenu : la sécurité est fermée, encore {1} m/s");
            t("{0} powered flip, {1}° to go, {2} m/s to burn", "{0} retournement moteurs allumés, encore {1}°, {2} m/s à consommer");
            t("{0} {1} m/s to go", "{0} encore {1} m/s");
            t("Entry guidance: heat guard on, flying into the airflow", "Guidage de rentrée : protection active, face au flux d'air");
            t("Entry guidance: lift {0}, angle of attack {1}°, attitude error {2}°", "Guidage de rentrée : portance {0}, angle d'attaque {1}°, erreur d'attitude {2}°");
            t("Entry guidance: over the top, turning for the way down ({0}° to go)", "Guidage de rentrée : sommet passé, rotation pour la descente (encore {0}°)");
            t("Entry guidance: coasting to the atmosphere", "Guidage de rentrée : croisière jusqu'à l'atmosphère");
            t("{0}, {1} to the side", "{0}, {1} sur le côté");
            t("Lift Bank", "Gîte de portance");
            t("Vertical Lift", "Portance verticale");
            t("Side Lift", "Portance latérale");
            t("Angle of Attack", "Angle d'attaque");
            t("Attitude Error", "Erreur d'attitude");
            t("Hottest Part", "Pièce la plus chaude");
            t("{0} of max", "{0} du max");
            t("Land is already running", "Atterrir est déjà en cours");
            t("Land refused to start", "Atterrir a refusé de démarrer");
            t("Return hand-over: {0}", "Relais du retour : {0}");
            t("Return hand-over: the entry guidance needs a body with an atmosphere.", "Relais du retour : le guidage de rentrée demande un corps avec atmosphère.");
            t("Return hand-over: the place is not a valid latitude and longitude.", "Relais du retour : le lieu n'a pas une latitude et une longitude valides.");
            t("Return hand-over: the coast does not come down (the periapsis is above the surface).",
              "Relais du retour : la trajectoire ne redescend pas (périapside au-dessus du sol).");
            t("Return hand-over: the engines give no thrust figure.", "Relais du retour : les moteurs ne donnent pas de poussée.");

            // Descent and touch-down executors
            t("Landing burn: final descent", "Poussée d'atterrissage : descente finale");
            t("Landing burn: braking to stop {0} m up", "Poussée d'atterrissage : arrêt prévu à {0} m");
            t("Landing burn: braking to stop {0} m up, {1} m to the target", "Poussée d'atterrissage : arrêt prévu à {0} m, à {1} m de la cible");
            t("Braking Ends", "Fin du freinage");
            t("{0} m up in {1} s", "à {0} m dans {1} s");
            t("Tilt", "Inclinaison");
            t("Pointing Off", "Écart de visée");
            t("Holding retrograde", "Maintien rétrograde");
            t("parachute open", "parachute ouvert");
            t("Under canopy", "Sous voile");
            t("Holding retrograde, waiting for the parachutes to open", "Maintien rétrograde, attente de l'ouverture des parachutes");
            t("Canopy", "Voile");
            t("Open", "Ouverte");
            t("Not open yet", "Pas encore ouverte");
            t("Waiting for speed Down", "Attente de la vitesse de descente");
            t("Free Time Warp", "Warp libre");
            t("Angle = {0}°", "Angle = {0}°");
            t("Final descent", "Descente finale");
            t("Tilt = {0}°, Angle = {1}°", "Inclinaison = {0}°, angle = {1}°");
            t("Terminal guidance", "Guidage final");
            t("Waiting for Vessel rotation", "Attente de la rotation du vaisseau");
            t("Max Speed", "Vitesse max");
            t("Delta Speed", "Écart de vitesse");
            t("Final Descent", "Descente finale");
            t("tilt {0}°, thrust x{1}", "inclinaison {0}°, poussée x{1}");
            t("Gravity", "Gravité");
            t("Gravity Dir. Factor", "Facteur de direction");
            t("Wanted Throttle", "Gaz voulus");
            t("Actual Throttle", "Gaz actuels");
            t("Max speed : {0} !!", "Vitesse max : {0} !!");
            t("delta speed  : {0}  m/s", "écart de vitesse : {0} m/s");
            t("dV consumed : {0} m/s", "Δv consommé : {0} m/s");
            t("gravity : {0}", "gravité : {0}");
            t("gravity_direction_factor : {0}", "facteur de direction : {0}");
            t("wanted_throttle : {0}", "gaz voulus : {0}");
        }
    }
}
