namespace SkySpaceAgency.AppUI.Localisation
{
    static partial class FrenchTable
    {
        // The Lift tab and the Lift pilot (the return plan is in French.LiftReturn.cs).
        static void Lift(Add t)
        {
            t("Launch window", "Fenêtre de tir");
            t("Vertical climb", "Montée verticale");
            t("Gravity turn", "Virage gravitationnel");
            t("Coast to Ap", "Vers l'Ap");
            t("Fine tuning", "Ajustement");
            t("Circularize", "Circularisation");
            t("In orbit", "En orbite");
            t("Ap set", "Ap atteint");
            t("Plane trim", "Plan");
            t("Hand-over", "Relais");
            t("Vertical rise", "Montée verticale");
            t("VerticalRise", "Montée verticale");
            t("Gravity Turn has no fixed curve: the path draws as it flies", "Le virage gravitationnel n'a pas de courbe fixe : la trajectoire se dessine en vol");
            t("atmosphere 70 km", "atmosphère 70 km");
            t("Ap 100 km", "Ap 100 km");
            t("KSC Pad 1", "Pas de tir 1 du KSC");

            t("LIFT", "DÉCOLLAGE");
            t("Mission plan", "Plan de mission");
            t("Gravity turn (exp.)", "Virage grav. (expé.)");
            t("Gravity Turn (exp.)", "Virage grav. (expé.)");
            t("Gravity Turn (Experimental)", "Virage gravitationnel (expérimental)");
            t("Guided", "Guidé");
            t("Gravity Turn", "Virage gravitationnel");
            t("Choose a body", "Choisir un corps");
            t("Orbit: the ascent to the Ap below. Transfer: wait on the pad for the transfer's parking-orbit plane, lift into it and trim it. Rendezvous: wait on the pad for the launch pass with the cheapest rendezvous, lift under the target vessel and hand over to the Rendezvous pilot",
              "Orbite : montée jusqu'à l'Ap ci-dessous. Transfert : attendre au sol le plan de l'orbite d'attente, y monter et l'ajuster. Rendez-vous : attendre au sol le passage le moins cher, monter sous la cible et passer la main au pilote de rendez-vous");
            t("The body of the transfer, every body grouped by parent; for a rendezvous, a vessel around the launch body",
              "Le corps du transfert (regroupés par parent) ; pour un rendez-vous, un vaisseau autour du corps de départ");
            t("Dock after the rendezvous", "Amarrer après le rendez-vous");
            t("After the rendezvous, dock with a free compatible port (Rendezvous tab rules)",
              "Après le rendez-vous, s'amarrer à un port libre compatible (règles de l'onglet Rendez-vous)");
            t("Target altitude", "Altitude visée");
            t("Guided: fixed pitch-over curve (the original K2-D2 ascent). Gravity Turn (Experimental): rises straight up, kicks over, then holds prograde and modulates the throttle to hold a target time to apoapsis. Orbit launches only; not yet flown in game",
              "Guidé : courbe d'inclinaison fixe (la montée K2-D2 d'origine). Virage gravitationnel (expérimental) : monte droit, bascule, puis suit le prograde en modulant les gaz pour garder un temps jusqu'à l'apoapside. Lancements vers une orbite seulement ; pas encore volé en jeu");
            t("Vertical climb to", "Montée verticale jusqu'à");
            t("45° pitch at", "45° à");
            t("5° pitch at", "5° à");
            t("Auto kick & hold", "Bascule automatique");
            t("Works out the best Pitch Kick and Hold Time for this rocket just before the kick, from its measured drag and its stages. Turn this off to set Pitch Kick and Hold Time yourself. Their last values are also used if it can't make a plan",
              "Calcule la meilleure bascule et le meilleur temps de maintien juste avant la bascule, d'après la traînée mesurée et les étages. Désactivez pour les régler vous-même. Leurs dernières valeurs servent aussi si aucun plan n'est possible");
            t("Kick speed", "Vitesse de bascule");
            t("Vertical speed the rocket needs to reach during the initial straight-up rise before it performs its pitch kick",
              "Vitesse verticale à atteindre pendant la montée droite avant la bascule");
            t("Pitch kick", "Angle de bascule");
            t("Tilt after the vertical rise, held until the velocity follows - prograde straight up has nothing to fall over from, so the turn needs this seed",
              "Inclinaison après la montée verticale, tenue jusqu'à ce que la vitesse suive : sans elle le virage ne commence pas");
            t("Hold time to apoapsis", "Temps jusqu'à l'Ap");
            t("Seconds to apoapsis the throttle holds during the turn. Lower makes a flatter climb (usually cheaper, but more time in thick air), higher a steeper one",
              "Secondes jusqu'à l'apoapside que les gaz maintiennent pendant le virage. Plus bas : montée plus plate (souvent moins chère, plus de temps dans l'air dense) ; plus haut : plus raide");
            t("Min throttle", "Gaz min");
            t("Throttle never goes below this during the turn. Near the end it keeps the rocket raising its apoapsis instead of levelling off in the air",
              "Les gaz ne descendent jamais sous cette valeur pendant le virage, pour continuer à monter l'apoapside");
            t("Max TWR", "TWR max");
            t("The throttle is held down so thrust never exceeds this many times the rocket's weight - keeps powerful rockets from climbing too steeply and fast through thick air",
              "Les gaz sont limités pour que la poussée ne dépasse pas ce multiple du poids : évite une montée trop raide et trop rapide dans l'air dense");
            t("Max dynamic pressure", "Pression dynamique max");
            t("The throttle eases off as the air pressure on the rocket nears this, to limit drag and aerodynamic stress",
              "Les gaz diminuent quand la pression de l'air approche cette valeur, pour limiter traînée et efforts");
            t("Coasting warp", "Warp en croisière");
            t("Auto warp while waiting to leave the atmosphere", "Warp automatique en attendant de sortir de l'atmosphère");
            t("Circularize once ascent complete", "Circulariser après la montée");
            t("Finish the ascent with a circularization burn at apoapsis. Off: the ascent ends once apoapsis is set, and you circularize yourself",
              "Finir la montée par une circularisation à l'apoapside. Désactivé : la montée s'arrête quand l'Ap est atteint et vous circularisez vous-même");
            t("Pause leaving atmosphere", "Pause à la sortie de l'atmosphère");
            t("When Circularize Once Ascent Complete is off: pause the game once the vessel is out of the atmosphere and apoapsis is set, so you can plan your circularization",
              "Sans circularisation automatique : met le jeu en pause hors de l'atmosphère une fois l'Ap atteint, pour préparer la circularisation");
            t("Max throttle", "Gaz max");
            t("Plan the return", "Prévoir le retour");
            t("Before the launch, check that the booster the chosen return place needs can come back (Return tab: the place). Reads the pad and flies a prediction of the ascent. It never fires or stages anything; it can only refuse to start when the check says the launch cannot be done as planned",
              "Avant le lancement, vérifier que le booster peut revenir au lieu choisi (onglet Retour). Lit le pas de tir et simule la montée. Ne déclenche rien ; peut seulement refuser de démarrer si le lancement est impossible tel que prévu");
            t("Roll program", "Programme de roulis");
            t("Roll the vessel to a chosen offset from its launch orientation once it clears the altitude below",
              "Faire rouler le vaisseau de l'angle choisi (par rapport au décollage) au-dessus de l'altitude ci-dessous");
            t("Roll altitude", "Altitude du roulis");
            t("Altitude at which the roll program executes", "Altitude à laquelle le roulis s'exécute");
            t("Roll angle (from launch)", "Angle de roulis (depuis le départ)");
            t("How many degrees to roll from the vessel's launch orientation (not an absolute compass heading)",
              "Nombre de degrés de roulis depuis l'orientation au décollage (pas un cap absolu)");
            t("Roll rate", "Vitesse de roulis");
            t("How fast the roll program is allowed to roll the vessel toward its target angle - lower is gentler but takes longer, higher settles faster but risks overshoot",
              "Vitesse de roulis autorisée : plus basse, plus douce mais plus longue ; plus haute, plus rapide avec un risque de dépassement");
            t("Heading correction", "Correction de cap");
            t("Correct the speed direction to fit the wanted heading", "Corriger la direction de la vitesse pour suivre le cap voulu");
            t("Ap alt error", "Erreur d'Ap");
            t("Final alt error", "Erreur finale");
            t("Reset Lift settings", "Réinitialiser le décollage");
            t("Ascent profile", "Profil de montée");
            t("altitude / downrange", "altitude / distance");
            t("Time to Ap", "Temps jusqu'à l'Ap");
            t("The return plan (Advanced > Plan the return)", "Le plan de retour (Avancé > Prévoir le retour)");
            t("Lift info", "Infos du décollage");
            t("End ascent alt: {0} km", "Fin de montée : {0} km");
            t("Final adjust alt: {0} km", "Ajustement final : {0} km");
            t("AP", "AP");
            t("TIME TO AP", "AVANT AP");
            t("Choose the target body.", "Choisissez le corps visé.");
            t("Start plans the parking orbit for {0} and the launch time, then waits on the pad and fires the first stage at T-0.",
              "Démarrer calcule l'orbite d'attente vers {0} et l'heure de lancement, attend au sol et allume le premier étage à T-0.");
            t("Choose the target vessel.", "Choisissez le vaisseau visé.");
            t("Start picks the launch pass for the cheapest rendezvous with {0}, waits on the pad, lifts into an orbit 10 km under it (at most the low orbit + 150 km) and hands over to the Rendezvous pilot.",
              "Démarrer choisit le passage le moins cher pour rejoindre {0}, attend au sol, monte sur une orbite 10 km en dessous (au plus l'orbite basse + 150 km) et passe la main au pilote de rendez-vous.");
            t("No stage with Δv in the game's stage data.", "Aucun étage avec du Δv dans les données du jeu.");
            t("The Lift pilot is not loaded yet", "Le pilote de décollage n'est pas encore chargé");
            t("Lift autopilot not enabled", "Pilote de décollage non activé");
            t("Status : {0}", "État : {0}");
            t("Status : {0} ({1})", "État : {0} ({1})");
            t("Final status : {0}", "État final : {0}");
            t("Not running", "À l'arrêt");
            t("The Lift pilot loads with the flight", "Le pilote de décollage se charge avec le vol");
            t("Start flies from the pad, in flight", "Démarrer vole depuis le pas de tir, en vol");
            t("Next: {0}", "Ensuite : {0}");
            t("Ready: {0} · Ap {1} km", "Prêt : {0} · Ap {1} km");
            t("Return margin", "Marge de retour");
            t("Spare delta-v kept on top of boostback + entry + landing, in percent (default 15). A bigger margin cuts the booster earlier and leaves the upper stage less. The Return pilot checks again at its own Start, with 10 %",
              "Δv gardé en plus du boostback, de la rentrée et de l'atterrissage, en pourcentage (15 par défaut). Plus de marge coupe le booster plus tôt et laisse moins à l'étage supérieur. Le pilote de retour revérifie à son démarrage avec 10 %");
            t("Booster to recover", "Booster à récupérer");
            t("The piece to bring back, named as the stage list on the right names the stage it burns in (S1 fires first). Auto: the plan proposes the lowest one that drops an engine, keeps your control part and burns out inside the atmosphere",
              "La partie à ramener, nommée comme l'étage où elle brûle dans la liste de droite (S1 s'allume en premier). Auto : la plus basse qui emporte un moteur, garde votre pièce de commande et s'éteint dans l'atmosphère");
            t("If the booster and the goal clash", "Si le booster et l'objectif se gênent");
            t("Recover: separate early for the booster even if the upper stage falls short, and warn. Lower goal: also fly the upper stage to the lower orbit the plan recommends (Orbit launches). Expend: fly as usual and give the booster up",
              "Récupérer : séparer tôt pour le booster, même si l'étage supérieur n'arrive pas au bout, avec un avertissement. Objectif réduit : envoyer aussi l'étage supérieur sur l'orbite plus basse proposée (lancements vers une orbite). Sacrifier : voler normalement et perdre le booster");
            t("Check the plan", "Vérifier le plan");
            t("Reads the pad and flies a prediction of the ascent (about a second), then shows what the plan found. Read-only: nothing is fired, staged or throttled. Start checks again by itself",
              "Lit le pas de tir et simule la montée (environ une seconde), puis montre le résultat. Lecture seule : rien n'est allumé ni séparé. Démarrer revérifie de lui-même");
            t("Checking…", "Vérification…");
            t("there is no active vessel to check", "aucun vaisseau actif à vérifier");
            t("no return place is chosen for this vessel: choose one on the Return tab", "aucun lieu de retour choisi pour ce vaisseau : choisissez-en un dans l'onglet Retour");
            t("the check failed ({0}: {1})", "la vérification a échoué ({0} : {1})");
            t("no plan was made for this run: no return place is chosen for this vessel, or the plan could not be made (see the log)",
              "aucun plan pour ce vol : pas de lieu de retour choisi, ou le plan n'a pas pu être fait (voir le journal)");
            t("S1 booster", "S1 booster");
            t("S2 upper", "S2 supérieur");
            t("S3 lander", "S3 atterrisseur");
            t("Gravity turn on track · AoA 2.1°", "Virage en cours · incidence 2,1°");
            t("Kerbin · KSC Pad 1", "Kerbin · pas de tir 1 du KSC");
            t("Next: coast at 41 km · stage 1 dry in 0:38", "Ensuite : croisière à 41 km · étage 1 vide dans 0:38");
            t("Running…", "En cours…");
            t("{0} kPa", "{0} kPa");

            // Lift pilot status
            t("The vessel was staged before the launch time and no engine is lit: the mod does not fire another stage on the pad. Revert to the launch, or light the engines yourself.",
              "Un étage a été déclenché avant l'heure du lancement et aucun moteur n'est allumé : le mod n'en déclenche pas un autre au sol. Revenez au lancement ou allumez les moteurs vous-même.");
            t("Ready for the {0} transfer: open the Transfer tab", "Prêt pour le transfert vers {0} : ouvrez l'onglet Transfert");
            t("In the parking orbit, but its plane is still {0}° off the {1} transfer's (more than {2}°): the Transfer tab will plan from this orbit",
              "En orbite d'attente, mais son plan est à {0}° de celui du transfert vers {1} (plus de {2}°) : l'onglet Transfert calculera depuis cette orbite");
            t("Gravity Turn flies Orbit launches only for now; using Guided", "Le virage gravitationnel ne sert que vers une orbite pour l'instant ; montée guidée");
            t("the pad wait", "l'attente au sol");
            t("the ascent", "la montée");
            t("the coast to the apoapsis", "la croisière vers l'apoapside");
            t("the apoapsis adjustment", "l'ajustement de l'apoapside");
            t("the circularization", "la circularisation");
            t("the hand-over", "le relais");
            t("choose a target in the Rendezvous tab, then start the rendezvous there", "choisissez une cible dans l'onglet Rendez-vous et lancez le rendez-vous là-bas");
            t("press Start again on the pad: the launch is planned again", "relancez Démarrer au sol : le lancement est recalculé");
            t("reach orbit by hand, then start the rendezvous from the Rendezvous tab (the target is set)",
              "atteignez l'orbite à la main, puis lancez le rendez-vous depuis l'onglet Rendez-vous (la cible est choisie)");
            t("circularize, then start the rendezvous from the Rendezvous tab (the target is set)",
              "circularisez, puis lancez le rendez-vous depuis l'onglet Rendez-vous (la cible est choisie)");
            t("start the rendezvous from the Rendezvous tab (the target is set)", "lancez le rendez-vous depuis l'onglet Rendez-vous (la cible est choisie)");
            t("Rendezvous with {0} stopped during {1}: {2}. Left to do: {3}", "Rendez-vous avec {0} arrêté pendant {1} : {2}. Reste à faire : {3}");
            t("Stop pressed", "Arrêt demandé");
            t("another pilot started", "un autre pilote a démarré");
            t("the scene changed (flight left)", "la scène a changé (sortie du vol)");
            t("the active vessel changed", "le vaisseau actif a changé");
            t("the mod is off in this campaign", "le mod est désactivé dans cette campagne");
            t("Rendezvous with {0} refused on the pad: {1}. Nothing was launched.", "Rendez-vous avec {0} refusé au sol : {1}. Rien n'a été lancé.");
            t("the target vessel no longer exists (recovered, destroyed, or docked elsewhere)", "le vaisseau cible n'existe plus (récupéré, détruit ou amarré ailleurs)");
            t("the target is landed", "la cible est posée");
            t("the target no longer orbits the launch body", "la cible n'orbite plus le corps de départ");
            t("In the parking orbit: the Rendezvous pilot takes over ({0} with {1}), see the Rendezvous tab",
              "En orbite d'attente : le pilote de rendez-vous prend le relais ({0} avec {1}), voir l'onglet Rendez-vous");
            t("rendezvous + docking", "rendez-vous + amarrage");
            t("rendezvous only", "rendez-vous seul");
            t("Rendezvous plan", "Plan de rendez-vous");
            t("planning with {0}...", "calcul avec {0}...");
            t("Launch in", "Lancement dans");
            t("Azimuth", "Azimut");
            t("Target plane", "Plan de la cible");
            t("Plane change left", "Changement de plan restant");
            t("Parking orbit", "Orbite d'attente");
            t("{0} km ({1})", "{0} km ({1})");
            t("{0} m/s, arrival {1}", "{0} m/s, arrivée {1}");
            t("first pass: no rendezvous", "1er passage : pas de rendez-vous");
            t("first pass {0} m/s", "1er passage {0} m/s");
            t("Launch pass", "Passage");
            t("{0} of {1}, {2}", "{0} sur {1}, {2}");
            t("Transfer plan", "Plan de transfert");
            t("planning for {0}...", "calcul vers {0}...");
            t("Plane inclination", "Inclinaison du plan");
            t("Transfer window", "Fenêtre de transfert");
            t("Lift stopped", "Décollage arrêté");
            t("return: not armed", "retour : non armé");
            t("return: armed", "retour : armé");
            t("return: FAILED", "retour : ÉCHEC");
            t("return: REFUSED", "retour : REFUSÉ");
            t("return: {0}", "retour : {0}");
            t("the target", "la cible");
            t("the Rendezvous pilot is not loaded", "le pilote de rendez-vous n'est pas chargé");
            t("No target vessel.", "Aucun vaisseau cible.");
            t("Ascent complete - plan your circularization at apoapsis", "Montée terminée : préparez la circularisation à l'apoapside");

            // Rendezvous launch
            t("Choose the rendezvous target.", "Choisissez la cible du rendez-vous.");
            t("The target is landed: a rendezvous needs a vessel in orbit.", "La cible est posée : un rendez-vous demande un vaisseau en orbite.");
            t("The target orbits {0}, not {1}: lift to orbit with the Orbit goal, then use Transfer + rendezvous + dock in the Rendezvous tab.",
              "La cible orbite {0} et non {1} : mettez-vous en orbite avec l'objectif Orbite, puis « Transfert + rendez-vous + amarrage » dans l'onglet Rendez-vous.");
            t("The target is not on a closed orbit.", "La cible n'est pas sur une orbite fermée.");
            t("The target's periapsis ({0} km) is inside the atmosphere or under the terrain of {1}.",
              "Le périapside de la cible ({0} km) est dans l'atmosphère ou sous le relief de {1}.");
            t("the low orbit ({0} km): the target's periapsis is too low for 10 km under it", "l'orbite basse ({0} km) : le périapside de la cible est trop bas pour passer 10 km dessous");
            t("capped at the low orbit + 150 km: the 4.3 phasing raises the rest", "plafonnée à l'orbite basse + 150 km : le phasage fait le reste");
            t("10 km under the target's periapsis", "10 km sous le périapside de la cible");
            t("No launch pass within {0}: {1}", "Aucun passage en {0} : {1}");
            t("No rendezvous from any of the {0} launch passes: {1}", "Aucun rendez-vous sur les {0} passages : {1}");
            t("the first pass would cost {0} m/s.", "le premier passage coûterait {0} m/s.");
            t("the first pass has no rendezvous.", "le premier passage n'a pas de rendez-vous.");
            t("Launch on pass {0} of {1} (in {2}): rendezvous for {3} m/s ({4} revolution(s), arrival {5}); {6}",
              "Lancement au passage {0} sur {1} (dans {2}) : rendez-vous pour {3} m/s ({4} révolution(s), arrivée {5}) ; {6}");
            t("The target's plane ({0}°) is below the site's latitude ({1}°): the closest plane is flown, then a {2}° plane match ({3} m/s) in orbit.",
              "Le plan de la cible ({0}°) est sous la latitude du site ({1}°) : vol sur le plan le plus proche, puis alignement de {2}° ({3} m/s) en orbite.");

            // Ascent controllers
            t("Apoapsis Alt.", "Alt. apoapside");
            t("Climb Rate", "Vitesse de montée");
            t("Pitch Target", "Assiette visée");
            t("Plane Correction", "Correction de plan");
            t("Plane Error", "Écart de plan");
            t("Plane error", "Écart de plan");
            t("Surface Heading", "Cap sol");
            t("Active", "Actif");
            t("Waiting for Altitude", "Attente de l'altitude");
            t("Roll Program", "Programme de roulis");
            t("Roll (from launch)", "Roulis (depuis le départ)");
            t("Roll Error", "Erreur de roulis");
            t("Coasting", "Croisière");
            t("End warp : {0} x{1}", "Fin du warp : {0} x{1}");
            t("Atm Density", "Densité atm.");
            t("Warning Ap is under Atm. limit", "Attention : Ap sous la limite de l'atmosphère");
            t("No vessel", "Aucun vaisseau");
            t("Circularize burn complete", "Circularisation terminée");
            t("Circularized - ascent complete", "Circularisé : montée terminée");
            t("Falling: full throttle", "En chute : pleins gaz");
            t("Hold time", "Temps de maintien");
            t("TWR", "TWR");
            t("Max Q", "Max Q");
            t("Plane trim: no transfer plan.", "Ajustement du plan : aucun plan de transfert.");
            t("Plane trim: no active engine for the {0} m/s plane change ({1}° off). Stage an engine and burn it yourself, or open the Transfer tab, which plans from this orbit.",
              "Ajustement du plan : aucun moteur actif pour le changement de {0} m/s ({1}° d'écart). Allumez un moteur et faites-le à la main, ou ouvrez l'onglet Transfert.");
            t("Plane trim: {0}", "Ajustement du plan : {0}");
            t("{0}° before the trim", "{0}° avant l'ajustement");
            t("no drag measurement - raise Kick Speed", "pas de mesure de traînée : augmentez la vitesse de bascule");
            t("Planning the turn...", "Calcul du virage...");
            t("No engine running yet - stage to lift off.", "Aucun moteur allumé : déclenchez un étage pour décoller.");
            t("TWR {0}: not enough thrust to lift off.", "TWR {0} : pas assez de poussée pour décoller.");
            t("Kick / Hold", "Bascule / maintien");
            t("Auto Not Used", "Auto non utilisé");
            t("Time to Apoapsis", "Temps jusqu'à l'Ap");
            t("Dynamic Pressure", "Pression dynamique");
            t("Prograde", "Prograde");
            t("prograde", "prograde");
            t("normal", "normal");
            t("orbital (thin air)", "orbital (air ténu)");
            t("{0} of its limit", "{0} de sa limite");
            t("{0} of its limit - nose up to cool", "{0} de sa limite, nez en haut pour refroidir");
            t("In the parking orbit: handing over to the Rendezvous pilot", "En orbite d'attente : relais au pilote de rendez-vous");
            t("no rendezvous plan", "aucun plan de rendez-vous");
            t("Hand-over to the Rendezvous pilot", "Relais au pilote de rendez-vous");
            t("Handing over", "Relais en cours");
            t("Rendezvous starts on the launch pad: the vessel is not landed.", "Le rendez-vous se lance depuis le pas de tir : le vaisseau n'est pas posé.");
            t("Cannot plan: no body under the vessel.", "Calcul impossible : aucun corps sous le vaisseau.");
            t("Cannot plan: {0}", "Calcul impossible : {0}");
            t("the launch body is not in the game's body list.", "le corps de départ n'est pas dans la liste du jeu.");
            t("another body", "un autre corps");
            t("the rendezvous target", "la cible du rendez-vous");
            t("Planning the launch for the rendezvous with {0}...", "Calcul du lancement vers {0}...");
            t("The rendezvous launch plan failed: {0}: {1}", "Le calcul du lancement a échoué : {0} : {1}");
            t("No rendezvous with {0}: {1}", "Pas de rendez-vous avec {0} : {1}");
            t("no liftoff within 5 s of the launch time", "pas de décollage dans les 5 s après l'heure du lancement");
            t("Prepare transfer starts on the launch pad: the vessel is not landed.", "La préparation du transfert se lance depuis le pas de tir : le vaisseau n'est pas posé.");
            t("Choose the transfer's target body.", "Choisissez le corps visé par le transfert.");
            t("The vessel is already at {0}: choose another body.", "Le vaisseau est déjà à {0} : choisissez un autre corps.");
            t("Planning the parking orbit for {0}...", "Calcul de l'orbite d'attente vers {0}...");
            t("The transfer plan failed: {0}: {1}", "Le calcul du transfert a échoué : {0} : {1}");
            t("No transfer to {0}: {1}", "Pas de transfert vers {0} : {1}");
            t("No transfer plan to solve again.", "Aucun plan de transfert à recalculer.");
            t("Waiting for the launch window: launch in {0}", "Attente de la fenêtre : lancement dans {0}");
            t("Launch in {0}: the mod stages at T-0", "Lancement dans {0} : le mod déclenche l'étage à T-0");
            t("Launch!", "Décollage !");
            t("the clock passed the launch time on the pad", "l'heure du lancement est passée au sol");
            t("Staging...", "Étagement...");
            t("Planning the transfer...", "Calcul du transfert...");
            t("Planning the rendezvous launch...", "Calcul du lancement...");
            t("Waiting on the pad", "Attente au sol");
        }
    }
}
