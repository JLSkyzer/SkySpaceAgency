namespace SkySpaceAgency.AppUI.Localisation
{
    static partial class FrenchTable
    {
        // Orbit and Nodes tabs, their pilots, attitude, drone, staging and the burns they share.
        static void OrbitAndNodes(Add t)
        {
            // Orbit
            t("ORBIT", "ORBITE");
            t("Tick the targets to change, then create the nodes. Unticked targets keep the current value. Start flies the plan with the Node pilot, one node at a time.",
              "Cochez les valeurs à changer, puis créez les nœuds. Les autres gardent leur valeur actuelle. Démarrer vole le plan avec le pilote de nœuds, un nœud à la fois.");
            t("Target orbit", "Orbite visée");
            t("From orbit", "Depuis l'orbite");
            t("From flyby", "Depuis un survol");
            t("Found from the trajectory: an open one (a flyby) is captured first, then shaped.",
              "Déduit de la trajectoire : une trajectoire ouverte (survol) est d'abord capturée, puis façonnée.");
            t("Ascending node", "Nœud ascendant");
            t("free", "libre");
            t("Not chosen: the plane change is made at the farther of the two orbital nodes.",
              "Non choisi : le changement de plan se fait au plus éloigné des deux nœuds orbitaux.");
            t("Change Ap", "Changer l'Ap");
            t("Change the apoapsis altitude", "Changer l'altitude de l'apoapside");
            t("Change Pe", "Changer le Pé");
            t("Change the periapsis altitude", "Changer l'altitude du périapside");
            t("Change inclination", "Changer l'inclinaison");
            t("Change the inclination (0 equatorial, 90 polar)", "Changer l'inclinaison (0 équatoriale, 90 polaire)");
            t("One node at a time", "Un nœud à la fois");
            t("Always on: the game keeps only one node of a plan, so each next node is made after the previous burn, from the orbit actually reached.",
              "Toujours actif : le jeu ne garde qu'un nœud d'un plan, donc chaque nœud suivant est créé après la poussée, depuis l'orbite réellement atteinte.");
            t("Orbit view", "Vue de l'orbite");
            t("top view", "vue de dessus");
            t("top view, {0}", "vue de dessus, {0}");
            t("Current orbit", "Orbite actuelle");
            t("PLAN", "PLAN");
            t("Each step is planned again from the orbit actually reached", "Chaque étape est recalculée depuis l'orbite réellement atteinte");
            t("Plan again now from the current orbit (the preview also follows the orbit by itself).",
              "Recalculer depuis l'orbite actuelle (l'aperçu suit aussi l'orbite de lui-même).");
            t("Create nodes", "Créer les nœuds");
            t("Ap", "Ap");
            t("Pe", "Pé");
            t("Inc", "Incl.");
            t("Tick at least one target (Ap, Pe or Inclination) first.", "Cochez d'abord au moins une valeur (Ap, Pé ou inclinaison).");
            t("The capture at {0} needs {1} m/s, the vessel has {2} m/s.", "La capture à {0} demande {1} m/s, le vaisseau en a {2}.");
            t("The capture at {0} needs {1} m/s, the vessel has {2} m/s. No node created.", "La capture à {0} demande {1} m/s, le vaisseau en a {2}. Aucun nœud créé.");
            t("Total Δv: {0} m/s", "Δv total : {0} m/s");
            t("Final orbit: Ap {0} km, Pe {1} km, inclination {2}°", "Orbite finale : Ap {0} km, Pé {1} km, inclinaison {2}°");
            t("No orbit to show: be in flight.", "Aucune orbite à montrer : soyez en vol.");
            t("The orbit shows in flight.", "L'orbite s'affiche en vol.");
            t("Total Δv", "Δv total");
            t("Plan complete", "Plan terminé");
            t("Plan stopped", "Plan arrêté");
            t("The plan shows in flight", "Le plan s'affiche en vol");
            t("No trajectory to plan from: be in flight.", "Aucune trajectoire de départ : soyez en vol.");
            t("Tick", "Cochez");
            t("Already on the target orbit: nothing to do.", "Déjà sur l'orbite visée : rien à faire.");
            t("Plan ready: {0} burn, {1}", "Plan prêt : {0} poussée, {1}");
            t("Plan ready: {0} burns, {1}", "Plan prêt : {0} poussées, {1}");
            t("Stop the Node pilot (the plan stays: Start goes on).", "Arrêter le pilote de nœuds (le plan reste : Démarrer reprend).");
            t("Fly the plan's node with the Node pilot; each next node is made after the burn.",
              "Voler le nœud du plan avec le pilote de nœuds ; chaque nœud suivant est créé après la poussée.");
            t("Create the node of the plan's first step (the classic \"Create maneuvers\").", "Créer le nœud de la première étape du plan.");
            t("Unexpected reference frame: computed inclination {0}°, game reports {1} (raw value). No node created.",
              "Repère inattendu : inclinaison calculée {0}°, le jeu donne {1} (valeur brute). Aucun nœud créé.");
            t("Could not plan the first step ({0}).", "Impossible de calculer la première étape ({0}).");
            t("Step 1/{0}: creating the node for '{1}'...", "Étape 1/{0} : création du nœud pour « {1} »...");
            t("Step 1/{0}: node created for '{1}'. Start flies the whole plan: each next step is planned from the orbit actually reached.",
              "Étape 1/{0} : nœud créé pour « {1} ». Démarrer vole tout le plan : chaque étape suivante part de l'orbite atteinte.");
            t("Warning: the game holds {0} node(s), 1 expected. Plan cancelled.", "Attention : le jeu garde {0} nœud(s), 1 attendu. Plan annulé.");
            t("1 · raise Ap · 412 m/s", "1 · monter l'Ap · 412 m/s");
            t("2 · circularize + plane · 690 m/s", "2 · circulariser + plan · 690 m/s");
            t("current 100 x 100 km, 0°", "actuelle 100 x 100 km, 0°");
            t("target 250 x 250 km, 45°", "visée 250 x 250 km, 45°");
            t("top view, Kerbin", "vue de dessus, Kerbin");
            t("1  Raise Ap to 250 km", "1  Monter l'Ap à 250 km");
            t("2  Circularize, tilt to 45°", "2  Circulariser, incliner à 45°");
            t("Plan ready: 2 burns, 1 102 m/s", "Plan prêt : 2 poussées, 1 102 m/s");
            t("Raise Ap", "Monter l'Ap");
            t("Circularize + plane", "Circulariser + plan");
            t("Check orbit", "Vérifier l'orbite");
            t("current {0}", "actuelle {0}");
            t("target {0}", "visée {0}");
            t("Set Ap {0} km", "Ap à {0} km");
            t("Set Pe {0} km", "Pé à {0} km");
            t("Set Ap {0} km in {1}", "Ap à {0} km dans {1}");
            t("Set Pe {0} km at apoapsis", "Pé à {0} km à l'apoapside");
            t("Set Ap {0} km {1}", "Ap à {0} km {1}");
            t("Set Pe {0} km {1}", "Pé à {0} km {1}");
            t("open, Pe {0} km, {1}", "ouverte, Pé {0} km, {1}");
            t("{0} x {1} km, {2}", "{0} x {1} km, {2}");
            t("at periapsis", "au périapside");
            t("at apoapsis", "à l'apoapside");
            t("at ascending node", "au nœud ascendant");
            t("at descending node", "au nœud descendant");
            t("in {0} min", "dans {0} min");
            t("as soon as possible", "au plus tôt");
            t("as soon as possible around the {0}", "au plus tôt autour de {0}");
            t("at the {0} periapsis", "au périapside autour de {0}");
            t("Capture {0} ({1} km)", "Capture {0} ({1} km)");
            t("Capture {0} ({1} km) first: {2} m/s.", "D'abord la capture {0} ({1} km) : {2} m/s.");
            t("Inclination {0}° {1}", "Inclinaison {0}° {1}");
            t("The trajectory hits the {0}: its periapsis is below the surface and no capture above it is possible any more.",
              "La trajectoire percute {0} : périapside sous la surface, plus aucune capture possible.");
            t("The trajectory enters the {0} atmosphere: no capture above it is possible any more.",
              "La trajectoire entre dans l'atmosphère de {0} : plus aucune capture possible au-dessus.");
            t("No capture possible: the vessel leaves the {0} SOI first, or the target Ap is beyond it.",
              "Capture impossible : le vaisseau sort d'abord de la sphère d'influence de {0}, ou l'Ap visé la dépasse.");
            t("Current trajectory escapes the body: planning needs a closed orbit.", "La trajectoire actuelle s'échappe : il faut une orbite fermée.");
            t("Current periapsis is inside the atmosphere or below the surface: circularize first (Lift or Node tab).",
              "Le périapside actuel est dans l'atmosphère ou sous la surface : circularisez d'abord (onglet Décollage ou Nœuds).");
            t("Target Pe is below the surface.", "Le Pé visé est sous la surface.");
            t("Target Pe is inside the atmosphere.", "Le Pé visé est dans l'atmosphère.");
            t("Target Pe cannot be higher than the target Ap.", "Le Pé visé ne peut pas dépasser l'Ap visé.");
            t("Target inclination must be between 0° and 180°.", "L'inclinaison visée doit être entre 0° et 180°.");

            // Nodes
            t("NODES", "NŒUDS");
            t("Align", "Alignement");
            t("Warp to node", "Warp au nœud");
            t("Ignite", "Allumage");
            t("Burn", "Poussée");
            t("radial out", "radial sortant");
            t("radial in", "radial entrant");
            t("no burn to point at", "aucune poussée à viser");
            t("aligned to {0}°", "aligné à {0}°");
            t("{0}° from the burn", "à {0}° de la poussée");
            t("Node {0}", "Nœud {0}");
            t("No maneuver node. Plot one on the map, or circularize below.", "Aucun nœud de manœuvre. Placez-en un sur la carte, ou circularisez ci-dessous.");
            t("Before T0", "Avant T0");
            t("Mid-duration", "À mi-durée");
            t("The node executor flies in flight, with a vessel", "L'exécution des nœuds se fait en vol, avec un vaisseau");
            t("Circularize at AP", "Circulariser à l'Ap");
            t("Circularize at PE", "Circulariser au Pé");
            t("Maneuver nodes", "Nœuds de manœuvre");
            t("Lead time", "Avance");
            t("Warp to the node", "Warp jusqu'au nœud");
            t("Pause the game when done", "Mettre en pause à la fin");
            t("TURN", "ROTATION");
            t("Max angular speed", "Vitesse angulaire max");
            t("Warp speed (safe - quick)", "Warp (sûr - rapide)");
            t("BURN", "POUSSÉE");
            t("Adjusting rate (precise - quick)", "Ajustement (précis - rapide)");
            t("Precision", "Précision");
            t("Steer during the burn", "Corriger pendant la poussée");
            t("START THE BURN AT", "DÉBUT DE LA POUSSÉE");
            t("Start before T0", "Commencer avant T0");
            t("Reset node settings", "Réinitialiser les nœuds");
            t("attitude and remaining Δv", "attitude et Δv restant");
            t("Hold attitude", "Tenir l'attitude");
            t("Elevation (−90 to 90)", "Élévation (−90 à 90)");
            t("Heading (0 to 360)", "Cap (0 à 360)");
            t("Hold", "Tenir");
            t("Burn data", "Données de poussée");
            t("Δv left", "Δv restant");
            t("Burn time", "Durée");
            t("Δv APPLIED", "Δv APPLIQUÉ");
            t("no node", "aucun nœud");
            t("NODE INFO", "INFOS DU NŒUD");
            t("Node", "Nœud");
            t("Release", "Relâcher");
            t("Holding attitude", "Attitude tenue");
            t("Attitude autopilot not enabled", "Pilote d'attitude non activé");
            t("{0} of {1} m/s", "{0} sur {1} m/s");
            t("Ctrl+O stops the run", "Ctrl+O arrête");
            t("{0} · Ctrl+O stops the run", "{0} · Ctrl+O arrête");
            t("Next: node 1 {0} · {1} m/s", "Ensuite : nœud 1 {0} · {1} m/s");
            t("Plot a node on the map, or circularize at Ap / Pe", "Placez un nœud sur la carte, ou circularisez à l'Ap / au Pé");
            t("Node in", "Nœud dans");
            t("(in the past)", "(passé)");
            t("dV", "Δv");
            t("ATTITUDE", "ATTITUDE");
            t("126 of 412 m/s", "126 sur 412 m/s");
            t("Burning, target orbit converging", "Poussée en cours, l'orbite visée converge");
            t("The engine is cut before any rails warp, never during a burn", "Le moteur est coupé avant tout warp sur rails, jamais pendant une poussée");
            t("Attitude", "Attitude");
            t("Drone", "Drone");
            t("Up", "Haut");
            t("Kill Speed", "Annuler la vitesse");
            t("Locked", "Verrouillé");
            t("Direct", "Direct");
            t("Free", "Libre");
            t("H-Speed", "Vitesse horiz.");
            t("Waiting for good sas direction", "Attente de la direction SAS");
            t("Angle = {0}° > {1}°", "Angle = {0}° > {1}°");
            t("Turning : {0} °", "Rotation : {0} °");

            // Node pilot status
            t("No active engine - stage or switch one on.", "Aucun moteur actif : déclenchez un étage ou allumez-en un.");
            t("No Node Created", "Aucun nœud créé");
            t("Node data glitched", "Données du nœud corrompues");
            t("That's a known KSP2 map-loading glitch - pop open the map view and I'll pick it back up.",
              "Bug connu du chargement de la carte : ouvrez la carte et le nœud sera repris.");
            t("That node's already in the past - replot it.", "Ce nœud est déjà passé : replacez-le.");
            t("Ready to execute node!", "Prêt à exécuter le nœud !");
            t("Planning the next step of the Orbit plan...", "Calcul de l'étape suivante du plan d'orbite...");
            t("Plan stopped: its node was edited by hand, the normal executor flies it.", "Plan arrêté : son nœud a été modifié à la main, l'exécution normale le vole.");
            t("Plan stopped: no orbit to plan the next step from.", "Plan arrêté : aucune orbite pour calculer l'étape suivante.");
            t("Ap {0} km, Pe {1} km, inclination {2}°", "Ap {0} km, Pé {1} km, inclinaison {2}°");
            t("Plan complete: {0}.", "Plan terminé : {0}.");
            t("Plan stopped: the next step cannot be planned ({0}). Reached {1}.", "Plan arrêté : étape suivante impossible ({0}). Atteint : {1}.");
            t("Plan stopped: the vessel is no longer around the body of the plan.", "Plan arrêté : le vaisseau n'est plus autour du corps du plan.");
            t("Plan stopped after {0} steps: the target is still out of reach. Reached {1}.", "Plan arrêté après {0} étapes : la cible reste hors d'atteinte. Atteint : {1}.");
            t("Step {0}/{1}: creating the node for '{2}'...", "Étape {0}/{1} : création du nœud pour « {2} »...");
            t("Plan stopped: the game did not take the node of step {0} ({1} node(s) on the plan).", "Plan arrêté : le jeu n'a pas pris le nœud de l'étape {0} ({1} nœud(s) sur le plan).");
            t("Step {0}/{1}: {2}, {3} m/s.", "Étape {0}/{1} : {2}, {3} m/s.");
            t("Plan stopped: step {0} refused ({1}).", "Plan arrêté : étape {0} refusée ({1}).");
            t("Circularizing: {0}", "Circularisation : {0}");
            t("Target orbit: {0}", "Orbite visée : {0}");
            t("Orbit plan: preparing the next step", "Plan d'orbite : préparation de l'étape suivante");
            t("No Maneuver Node", "Aucun nœud de manœuvre");
            t("Invalid Maneuver Node", "Nœud de manœuvre non valide");
            t("Turning: {0}", "Rotation : {0}");
            t("Warping: {0}", "Warp : {0}");
            t("Waiting to Burn: {0}", "Attente de la poussée : {0}");
            t("Burning: {0}", "Poussée : {0}");
            t("Node In The Past", "Nœud passé");
            t("No Active Engine", "Aucun moteur actif");

            // Burns, warp, turning
            t("Ignition in {0}", "Allumage dans {0}");
            t("Ignition in {0}, {1}° off", "Allumage dans {0}, {1}° d'écart");
            t("{0} m/s remaining", "{0} m/s restants");
            t("Burn complete - {0} m/s error", "Poussée terminée : {0} m/s d'écart");
            t("Standing by...", "En attente...");
            t("No active engine - stage or switch one on", "Aucun moteur actif : déclenchez un étage ou allumez-en un");
            t("Burning!", "Poussée !");
            t("No apoapsis: the trajectory doesn't come back.", "Pas d'apoapside : la trajectoire ne revient pas.");
            t("Already past apoapsis and falling: the next apoapsis comes after impact. Burn prograde now, or use Circularize at PE once in a stable orbit.",
              "Apoapside passé, vous retombez : le prochain vient après l'impact. Poussez en prograde maintenant, ou circularisez au Pé une fois en orbite stable.");
            t("Can't circularize at PE - already past periapsis on this trajectory, it's now outbound for good.",
              "Impossible de circulariser au Pé : périapside déjà passé sur une trajectoire qui s'en va.");
            t("Could not compute the circularization burn.", "Impossible de calculer la circularisation.");
            t("No engine to circularize with.", "Aucun moteur pour circulariser.");
            t("Circularizing: {0} m/s left", "Circularisation : encore {0} m/s");
            t("Circularized ({0} m/s left)", "Circularisé (reste {0} m/s)");
            t("circularization burn", "poussée de circularisation");
            t("No thrust — stage?", "Pas de poussée : déclencher un étage ?");
            t("Invalid target orbit.", "Orbite visée non valide.");
            t("Could not compute the burn to the target orbit.", "Impossible de calculer la poussée vers l'orbite visée.");
            t("Invalid burn guidance.", "Guidage de poussée non valide.");
            t("Could not compute the burn ({0}).", "Impossible de calculer la poussée ({0}).");
            t("Could not turn to the burn direction before warping to it: check SAS and reaction wheels.",
              "Impossible de viser la poussée avant le warp : vérifiez le SAS et les roues de réaction.");
            t("Aligning before the warp: {0}° off, {1}°/s, burn in {2}", "Alignement avant le warp : {0}° d'écart, {1}°/s, poussée dans {2}");
            t("Could not align with the burn direction: check SAS and reaction wheels.", "Impossible de s'aligner sur la poussée : vérifiez le SAS et les roues de réaction.");
            t("Late ignition: +{0}, {1}° off", "Allumage en retard : +{0}, {1}° d'écart");
            t("Burn in {0}, {1}° off - {2}", "Poussée dans {0}, {1}° d'écart - {2}");
            t("Lost the orbit state: {0} stopped.", "Orbite perdue : {0} arrêté.");
            t("Burn diverging: aborted (check the [{0}] log).", "La poussée diverge : abandonnée (voir le journal [{0}]).");
            t("Target orbit: {0} m/s left", "Orbite visée : encore {0} m/s");
            t("Target orbit reached ({0} m/s left)", "Orbite visée atteinte (reste {0} m/s)");
            t("Frame check failed: aborted.", "Contrôle du repère raté : abandon.");
            t("start in {0} s", "début dans {0} s");
            t("Warping to the {0}...", "Warp vers : {0}...");
            t("Late ignition: aligning for the {0}...", "Allumage en retard : alignement pour {0}...");
            t("Aligning for the {0}...", "Alignement pour {0}...");
            t("Δv applied unknown", "Δv appliqué inconnu");
            t("Δv applied {0} m/s, planned {1} m/s", "Δv appliqué {0} m/s, prévu {1} m/s");
            t("Engines dry: staging...", "Moteurs à sec : étage suivant...");
            t("Locked on!", "Aligné !");
            t("Lining up... {0}° to go", "Alignement... encore {0}°");
            t("Holding steady...", "Stabilisé...");
            t("Aligning...", "Alignement...");
            t("Attitude correction: {0}° (limit {1}°)", "Correction d'attitude : {0}° (limite {1}°)");
            t("Warp ends in {0} (x{1})", "Fin du warp dans {0} (x{1})");
            t("Warping ahead...", "Warp en cours...");
            t("{0}cannot read the next stage ({1}: {2}). Stage manually.", "{0}impossible de lire l'étage suivant ({1} : {2}). Larguez à la main.");
            t("{0}the vessel's parts or stages are not available. Stage manually.", "{0}pièces ou étages indisponibles. Larguez à la main.");
            t("{0}the engines give no thrust and no stage is left.", "{0}les moteurs ne poussent pas et il n'y a plus d'étage.");
            t("{0}the next stage would drop {1}. Stage manually.", "{0}l'étage suivant larguerait {1}. Larguez à la main.");
            t("{0}cannot tell what the next stage would drop ({1}). Stage manually.", "{0}impossible de savoir ce que larguerait l'étage suivant ({1}). Larguez à la main.");
            t("Burn stopped:", "Poussée arrêtée :");
        }
    }
}
