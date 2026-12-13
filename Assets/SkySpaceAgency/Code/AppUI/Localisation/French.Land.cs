namespace SkySpaceAgency.AppUI.Localisation
{
    static partial class FrenchTable
    {
        // The Land tab: plan, views, safety, status, timeline, hints, target.
        static void Land(Add t)
        {
            t("Landing plan", "Plan d'atterrissage");
            t("Propulsive", "Propulsif");
            t("Parachute", "Parachute");
            t("Vacuum", "Vide");
            t("Atmosphere", "Atmosphère");
            t("atmospheric profile", "profil atmosphérique");
            t("vacuum profile", "profil dans le vide");
            t("Precision landing", "Atterrissage de précision");
            t("Parachute mode: deorbit with the engines, jettison the service module and land under the parachutes near the target",
              "Mode parachute : désorbitation aux moteurs, largage du module de service et descente sous parachutes près de la cible");
            t("Precision: Parachute mode only on atmospheric bodies.", "Précision : mode parachute seulement sur les corps avec atmosphère.");
            t("Deploy legs early", "Sortir les pieds tôt");
            t("Propulsive landing: deploy the legs when braking starts instead of at Touch Down",
              "Atterrissage propulsif : sortir les pieds au début du freinage et non au toucher");
            t("Steer toward a chosen landing site instead of braking straight down wherever the current course lands",
              "Se diriger vers un site choisi au lieu de freiner là où la trajectoire actuelle tombe");
            t("Deploy the landing legs when braking starts instead of at Touch Down", "Sortir les pieds au début du freinage et non au toucher");
            t("Heat guard", "Protection thermique");
            t("automatic · on at {0} %, off under {1} %", "auto · dès {0} %, arrêt sous {1} %");
            t("coordinates", "coordonnées");
            t("waypoint", "repère");
            t("Atmospheric descent: above 75 % of an engine's max temperature the pilot thrusts retrograde, until it is under 70 %. It alerts above 90 %. Always on.",
              "Descente atmosphérique : au-delà de 75 % de la température max d'un moteur, le pilote pousse en rétrograde jusqu'à repasser sous 70 %. Alerte au-delà de 90 %. Toujours active.");
            t("Land with stage", "Se poser avec l'étage");
            t("Brake with the lower stages first, drop them when they are empty or at the drop height, and land on the chosen stage. The current stage lands as before.",
              "Freiner d'abord avec les étages du bas, les larguer quand ils sont vides ou à l'altitude de largage, puis se poser avec l'étage choisi. L'étage actuel se pose comme avant.");
            t("BOOST-BACK", "BOOSTBACK");
            t("Boost-back", "Boostback");
            t("Entry angle of attack", "Angle d'attaque à la rentrée");
            t("Entry steepness", "Raideur de la rentrée");
            t("Boost-back flip", "Retournement du boostback");
            t("Powered", "Moteurs allumés");
            t("Unpowered", "Moteurs coupés");
            t("PRECISION LANDING", "ATTERRISSAGE DE PRÉCISION");
            t("Max steering angle", "Angle de guidage max");
            t("Largest tilt off vertical the terminal guidance may use below the Touch Down altitude; it also sizes the lateral Δv reserve. 0 refuses precision landing.",
              "Inclinaison maximale que le guidage final peut utiliser sous l'altitude de toucher ; elle fixe aussi la réserve de Δv latérale. 0 refuse l'atterrissage de précision.");
            t("WARP", "WARP");
            t("Auto warp", "Warp automatique");
            t("Warp time before burn", "Warp avant la poussée");
            t("Rotation warp duration", "Durée du warp en rotation");
            t("During Rotation Warp, Attitude is checked", "Pendant le warp en rotation, l'attitude est vérifiée");
            t("Safe warp rotation", "Rotation sûre en warp");
            t("Max angle (stop warp when reached)", "Angle max (arrête le warp quand il est atteint)");
            t("BRAKE", "FREINAGE");
            t("Burn before", "Pousser avant de");
            t("TOUCH DOWN", "TOUCHER");
            t("Start touch-down altitude", "Altitude de début du toucher");
            t("Altitude for starting Touch-Down Phase", "Altitude à laquelle commence la phase de toucher");
            t("Max angle", "Angle max");
            t("Max Angle for Final touch Down", "Angle max pour le toucher final");
            t("Altitude / speed ratio", "Rapport altitude / vitesse");
            t("safe", "sûr");
            t("danger", "risqué");
            t("Speed is based on altitude (Safe - Danger)", "La vitesse dépend de l'altitude (sûr - risqué)");
            t("Touch-down speed", "Vitesse au toucher");
            t("PRECISION RETURN", "RETOUR DE PRÉCISION");
            t("Reentry drag scale", "Coefficient de traînée");
            t("Multiplies the capsule's drag in the reentry prediction. 1 = the game's drag data. After a precision return, this tab suggests a value from where the capsule really landed.",
              "Multiplie la traînée de la capsule dans la prédiction de rentrée. 1 = les données du jeu. Après un retour de précision, l'onglet propose une valeur d'après le point de chute réel.");
            t("Resets both profiles (atmospheric and vacuum)", "Réinitialise les deux profils (atmosphère et vide)");
            t("Drop lower stage at the latest at (km)", "Larguer l'étage du bas au plus tard à (km)");
            t("automatic", "automatique");
            t("Landing with a chosen stage: drop the lower stage at this height above the ground at the latest. Empty = automatic. A value raises the drop height, never below the safe one.",
              "Atterrissage avec un étage choisi : larguer l'étage du bas au plus tard à cette hauteur au-dessus du sol. Vide = automatique. Une valeur relève l'altitude de largage, jamais sous l'altitude sûre.");
            t("Descent profile", "Profil de descente");
            t("No descent prediction yet: it appears on a collision course, or once a planned descent starts.",
              "Pas encore de prédiction de descente : elle apparaît sur une trajectoire de collision, ou quand une descente prévue commence.");
            t("No descent prediction yet.", "Pas encore de prédiction de descente.");
            t("Descent prediction not readable.", "Prédiction de descente illisible.");
            t("Safety", "Sécurité");
            t("Hottest part · none read", "Pièce la plus chaude · aucune lue");
            t("Hottest part · {0}", "Pièce la plus chaude · {0}");
            t("No atmosphere here: no reentry heating to watch.", "Pas d'atmosphère ici : pas d'échauffement de rentrée à surveiller.");
            t("Δv needed", "Δv nécessaire");
            t("Δv on board", "Δv à bord");
            t("Touchdown", "Toucher");
            t("Time to impact", "Impact dans");
            t("Landing info", "Infos d'atterrissage");
            t("Touch Down", "Toucher");
            t("Touch down", "Toucher");
            t("Landing…", "Atterrissage…");
            t("landing pilot changed", "pilote d'atterrissage changé");
            t("window closed", "fenêtre fermée");
            t("Landing is only available in Flight View", "L'atterrissage n'est disponible qu'en vue de vol");
            t("Quick Warp", "Warp rapide");
            t("Rotating Warp", "Warp en rotation");
            t("Waiting : {0}", "Attente : {0}");
            t("Cannot stop before the ground!", "Impossible de s'arrêter avant le sol !");
            t("Brake !", "Freinage !");
            t("Touch Down...", "Toucher...");
            t("Parachute descent...", "Descente sous parachutes...");
            t("Landing autopilot not enabled", "Pilote d'atterrissage non activé");
            t("Boost-back burn", "Poussée de boostback");
            t("Entry guidance", "Guidage de rentrée");
            t("Deorbit burn", "Poussée de désorbitation");
            t("Pre-brake before the atmosphere", "Pré-freinage avant l'atmosphère");
            t("Atmospheric coast, surface retrograde", "Croisière atmosphérique, rétrograde surface");
            t("Atmospheric coast: slowing down to cool", "Croisière atmosphérique : ralentir pour refroidir");
            t("Precision: measuring the body's rotation", "Précision : mesure de la rotation du corps");
            t("Precision: orbit preparation", "Précision : préparation de l'orbite");
            t("Precision: plane change", "Précision : changement de plan");
            t("Precision: deorbit burn", "Précision : désorbitation");
            t("Precision: mid-course correction", "Précision : correction à mi-course");
            t("Precision: coast to the service module jettison", "Précision : croisière jusqu'au largage du module de service");
            t("Precision: jettisoning the service module", "Précision : largage du module de service");
            t("Fall Speed", "Vitesse de chute");
            t("Legs", "Pieds");
            t("Parachutes", "Parachutes");
            t("{0} deployed, {1} semi, {2} armed, {3} stowed", "{0} déployés, {1} semi, {2} armés, {3} repliés");
            t("Collision In", "Collision dans");
            t("Collision Speed", "Vitesse d'impact");
            t("Start Burn In", "Poussée dans");
            t("Burn Duration", "Durée de poussée");
            t("Predicted Landing", "Atterrissage prévu");
            t("Target Error", "Écart à la cible");
            t("Precision Phase", "Phase de précision");
            t("no prediction yet", "pas encore de prédiction");
            t("no prediction", "pas de prédiction");
            t("Hottest Engine", "Moteur le plus chaud");
            t("Stage Drop", "Largage d'étage");
            t("{0} left, at {1} at the latest", "{0} restants, au plus tard à {1}");
            t("Burned", "Consommé");
            t("Stage {0} (landing stage, {1} drop(s) left)", "Étage {0} (étage d'atterrissage, {1} largage(s) restant(s))");
            t("Hottest engine · {0}", "Moteur le plus chaud · {0}");
            t("Hottest engine · none read", "Moteur le plus chaud · aucun lu");
            t("Predicted peak {#0} % ·", "Pic prévu {0} % ·");
            t("Predicted peak {#0} %", "Pic prévu {0} %");
            t("now —", "actuel —");
            t("now {0} %", "actuel {0} %");
            t("guard on", "protection active");
            t("impact prediction · curve drawn between its ends", "prédiction d'impact · courbe tracée entre ses extrémités");
            t("predicted with drag and heating", "prédit avec traînée et échauffement");
            t("Brake · in {0}", "Freinage · dans {0}");
            t("Brake", "Freinage");
            t("Drop stage · {0}", "Largage · {0}");
            t("Drop stage", "Largage");
            t("Drop stage 1", "Largage étage 1");
            t("Drop stage 1 · {0}", "Largage étage 1 · {0}");
            t("Drop stages", "Largages");
            t("target · predicted {0} off", "cible · prévu à {0}");
            t("predicted touchdown", "toucher prévu");
            t("peak heating · {0} %", "pic de chaleur · {0} %");
            t("Deorbit · {0} m/s", "Désorbitation · {0} m/s");
            t("Pre-brake · {0} m/s", "Pré-freinage · {0} m/s");
            t("atmosphere {0} km", "atmosphère {0} km");
            t("{0} % guard", "seuil {0} %");
            t("LAND", "ATTERRISSAGE");
            t("ALT", "ALT");
            t("SPEED", "VITESSE");
            t("TARGET", "CIBLE");
            t("HOTTEST PART", "PIÈCE LA PLUS CHAUDE");
            t("Heat guard · thrusting retrograde", "Protection thermique · poussée rétrograde");
            t("{0} at {1} %", "{0} à {1} %");
            t("Land arms the parachutes, or flies the precision return when it is on",
              "Atterrir arme les parachutes, ou fait le retour de précision s'il est activé");
            t("Collision course detected: Brake plans the burn from here", "Trajectoire de collision : le freinage est calculé d'ici");
            t("No collision course: Brake plans the descent (deorbit, then the brake)",
              "Pas de collision prévue : Atterrir planifie la descente (désorbitation puis freinage)");
            t("Duna base site", "Site de base sur Duna");
            t("Stage {0} · brake with stage {1} first", "Étage {0} · freiner d'abord avec l'étage {1}");
            t("Stage {0} (current)", "Étage {0} (actuel)");
            t("Landing feasible · {0} % Δv margin", "Atterrissage faisable · marge Δv {0} %");
            t("Δv short: {0} m/s more needed (with the {1} % margin)", "Δv insuffisant : il manque {0} m/s (marge de {1} % comprise)");
            t("The pre-brake keeps the engines under 70 % of their max temperature", "Le pré-freinage garde les moteurs sous 70 % de leur température max");
            t("Atmospheric coast: surface retrograde, the heat guard thrusts above 75 %", "Croisière : rétrograde surface, la protection pousse au-delà de 75 %");
            t("Deorbit burn: lowers the periapsis into the descent", "Désorbitation : abaisse le périapside pour descendre");
            t("Warping to the braking burn", "Warp jusqu'au freinage");
            t("Braking burn: stops above the ground", "Freinage : arrêt au-dessus du sol");
            t("Touch down: the fall speed follows the altitude", "Toucher : la vitesse de chute suit l'altitude");
            t("Parachute descent: the game opens the armed parachutes", "Descente : le jeu ouvre les parachutes armés");
            t("Jettisoning the service module", "Largage du module de service");
            t("Coasting to the service module jettison", "Croisière jusqu'au largage du module de service");

            // Timeline
            t("Deorbit", "Désorbitation");
            t("Pre-brake", "Pré-freinage");
            t("Atmospheric coast", "Croisière atmo");
            t("Warp to burn", "Warp");
            t("Orbit prep", "Préparation");
            t("Plane change", "Plan");
            t("Mid-course", "Mi-course");
            t("Coast to jettison", "Avant largage");
            t("Jettison", "Largage");

            // Target picker
            t("Choose the target among KSC, the point picked on the map and the waypoints of this body",
              "Choisir la cible : KSC, le point choisi sur la carte ou les repères de ce corps");
            t("Here", "Ici");
            t("Coordinates", "Coordonnées");
            t("No target", "Aucune cible");
            t("Custom coordinates", "Coordonnées libres");
            t("Custom", "Libre");
            t("Waypoint", "Repère");
            t("Picked point", "Point choisi");
            t("mission waypoint", "repère de mission");
            t("launch site", "site de lancement");
            t("picked on map", "choisi sur la carte");
            t("No body", "Aucun corps");
            t("no body", "aucun corps");
            t("Pick on map", "Choisir sur la carte");
            t("Click the body in the map view to set the landing target", "Cliquez sur le corps dans la carte pour placer la cible");
            t("Click the body… (Esc)", "Cliquez le corps… (Échap)");
            t("Map picking unavailable in this game version", "Choix sur la carte indisponible dans cette version du jeu");
            t("Open the map (M), then click the body.", "Ouvrez la carte (M), puis cliquez sur le corps.");
            t("Redux's Waypoints window also saved this click as a waypoint.", "La fenêtre des repères de Redux a aussi enregistré ce clic.");
            t("cancelled from the button", "annulé par le bouton");
            t("Picked point is not a valid position: ignored.", "Le point choisi n'est pas une position valide : ignoré.");
            t("Picked point is on {0}, not {1}: ignored.", "Le point choisi est sur {0} et non {1} : ignoré.");
            t("Target set to ({0}, {1}).", "Cible placée à ({0}, {1}).");
            t("Position not readable: {0}", "Position illisible : {0}");
            t("The vessel's position is not valid: ignored.", "La position du vaisseau n'est pas valide : ignorée.");
            t("Target set under the vessel ({0}, {1}).", "Cible placée sous le vaisseau ({0}, {1}).");
            t("Land tab hidden", "onglet Atterrir masqué");
            t("no landing pilot", "pas de pilote d'atterrissage");
            t("landing started", "atterrissage lancé");
            t("vessel changed", "vaisseau changé");
            t("left flight and map view", "sortie du vol et de la carte");
            t("landing profile changed", "profil d'atterrissage changé");
            t("Escape", "Échap");
            t("Map picking failed: {0}", "Le choix sur la carte a échoué : {0}");
            t("Map picking failed: could not read the placement state ({0}).", "Le choix sur la carte a échoué : état du placement illisible ({0}).");

            // Gear and parachutes
            t("No legs", "Aucun pied");
            t("{0} leg: {1}", "{0} pied : {1}");
            t("{0} legs: {1}", "{0} pieds : {1}");
            t("{0} parachute(s): {1} stowed, {2} armed, {3} semi-deployed, {4} deployed, {5} cut",
              "{0} parachute(s) : {1} repliés, {2} armés, {3} semi-déployés, {4} déployés, {5} coupés");
        }
    }
}
