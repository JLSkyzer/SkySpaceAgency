namespace SkySpaceAgency.AppUI.Localisation
{
    static partial class FrenchTable
    {
        // The Transfer tab, the plan (search, gravity assists), its pilot, the launch window and dates.
        static void Transfer(Add t)
        {
            // Dates and durations (the game's 6 h days)
            t("Y{#0}, D{#1}, {#2}h {#3}m", "A{0}, J{1}, {2}h {3}m");
            t("{#0}y {#1}d {#2}h", "{0}a {1}j {2}h");
            t("{#0}y {#1}d", "{0}a {1}j");
            t("{#0}d {#1}h", "{0}j {1}h");
            t("{#0}d", "{0}j");
            t("no limit", "sans limite");
            t("{0}, in {1}", "{0}, dans {1}");
            t("{0}, done", "{0}, fait");
            t("{0}, now", "{0}, maintenant");

            // Tab
            t("TRANSFER", "TRANSFERT");
            t("Every stage can pay its burns", "Chaque étage peut payer ses poussées");
            t("Every step is explained before it flies · resumes after save / load", "Chaque étape est expliquée avant d'être volée · reprend après sauvegarde / chargement");
            t("Wait for window", "Attente fenêtre");
            t("Injection", "Injection");
            t("Leave SOI", "Sortie SOI");
            t("Capture", "Capture");
            t("Flyby", "Survol");
            t("Ejection · 1 061 m/s", "Éjection · 1 061 m/s");
            t("Leave Kerbin SOI", "Sortie de la SOI de Kerbin");
            t("Mid-course correction", "Correction à mi-course");
            t("Enter Duna SOI", "Entrée dans la SOI de Duna");
            t("Capture · 317 m/s", "Capture · 317 m/s");
            t("Destination", "Destination");
            t("choose a body", "choisir un corps");
            t("Arrival", "Arrivée");
            t("Capture into orbit", "Capture en orbite");
            t("Low circular orbit", "Orbite basse circulaire");
            t("Capture periapsis", "Périapside de capture");
            t("Capture apoapsis", "Apoapside de capture");
            t("Prepare only (I fly the nodes)", "Préparer seulement (je vole les nœuds)");
            t("Use gravity assist", "Assistance gravitationnelle");
            t("Set the arrival inclination", "Choisir l'inclinaison d'arrivée");
            t("Max trip (days of 6 h)", "Durée max (jours de 6 h)");
            t("Transfer map", "Carte du transfert");
            t("not to scale", "pas à l'échelle");
            t("Phase angle", "Angle de phase");
            t("Trip time", "Durée du trajet");
            t("Encounter", "Rencontre");
            t("Δv budget", "Budget Δv");
            t("Plan details", "Détails du plan");
            t("Steps", "Étapes");
            t("Stages", "Étages");
            t("The bodies show here in flight.", "Les corps s'affichent ici en vol.");
            t("Choose a target, then Plan.", "Choisissez une cible, puis Planifier.");
            t("No body to aim at yet.", "Aucun corps à viser pour l'instant.");
            t("Flyby periapsis", "Périapside du survol");
            t("Cancel search", "Arrêter la recherche");
            t("Re-plan", "Recalculer");
            t("Searching", "Recherche");
            t("no plan yet", "pas encore de plan");
            t("Estimate: {0}", "Estimation : {0}");
            t("Case", "Cas");
            t("Departure", "Départ");
            t("Trip", "Trajet");
            t("of {0} m/s", "sur {0} m/s");
            t("Left after arrival", "Restant à l'arrivée");
            t("Short by", "Il manque");
            t("The stages cannot pay every burn.", "Les étages ne peuvent pas payer toutes les poussées.");
            t("{0} system · not to scale", "système {0} · pas à l'échelle");
            t("Kerbol system · not to scale", "système de Kerbol · pas à l'échelle");
            t("Warning: {0}", "Attention : {0}");
            t("Next: {0} · {1}", "Ensuite : {0} · {1}");
            t("of 2 070 m/s", "sur 2 070 m/s");
            t("Ejection", "Éjection");
            t("Corrections (est.)", "Corrections (est.)");
            t("Choose a target body.", "Choisissez un corps cible.");
            t("Capture into {0} km above {1}: 10 km above its atmosphere.", "Capture à {0} km au-dessus de {1} : 10 km au-dessus de son atmosphère.");
            t("Fly past at {0} km above {1}: 10 km above its atmosphere.", "Survol à {0} km au-dessus de {1} : 10 km au-dessus de son atmosphère.");
            t("Capture into {0} km above {1}: 10 km above its highest terrain.", "Capture à {0} km au-dessus de {1} : 10 km au-dessus de son plus haut relief.");
            t("Fly past at {0} km above {1}: 10 km above its highest terrain.", "Survol à {0} km au-dessus de {1} : 10 km au-dessus de son plus haut relief.");
            t("Lowest safe altitude at {0}: {1} km.", "Altitude sûre minimale autour de {0} : {1} km.");
            t("{0} · done", "{0} · fait");
            t("Reserve", "Réserve");
            t("reserve", "réserve");
            t("Orbit change", "Changement d'orbite");
            t("Leave {0} SOI", "Sortie SOI {0}");
            t("Flyby {0}", "Survol {0}");
            t("Flyby ({0})", "Survol ({0})");
            t("Injection burn ({0})", "Injection ({0})");
            t("Plane change ({0})", "Changement de plan ({0})");
            t("Orbit change ({0})", "Changement d'orbite ({0})");
            t("SOI exit ({0})", "Sortie de SOI ({0})");
            t("Capture burn ({0})", "Capture ({0})");
            t("Re-aim burn ({0})", "Réajustement ({0})");
            t("Correction after the escape ({0})", "Correction après la sortie ({0})");
            t("Mid-course correction ({0})", "Correction à mi-course ({0})");
            t("Approach correction ({0})", "Correction d'approche ({0})");
            t("Flyby (no burn) ({0})", "Survol sans poussée ({0})");

            // Map
            t("Kerbol", "Kerbol");
            t("Kerbin", "Kerbin");
            t("Gilly", "Gilly");
            t("Ike", "Ike");
            t("44.3° now · 44.0° go", "44.3° · départ 44.0°");
            t("{0}° now · {1}° go", "{0}° · départ {1}°");
            t("231 days", "231 jours");
            t("Pe {0} km", "Pé {0} km");
            t("Plan a transfer: its trajectory shows here.", "Planifiez un transfert : sa trajectoire s'affiche ici.");
            t("{0} · depart", "{0} · départ");
            t("{0} · arrive", "{0} · arrivée");
            t("{0} today", "{0} aujourd'hui");
            t("ejection node", "nœud d'éjection");
            t("{0} · flyby", "{0} · survol");

            // Step names (pilot and readouts)
            t("orbit change", "changement d'orbite");
            t("injection burn", "injection");
            t("Injection burn", "Injection");
            t("SOI exit", "sortie de SOI");
            t("capture burn", "capture");
            t("Capture burn", "Capture");
            t("flyby", "survol");
            t("flyby (no burn)", "survol sans poussée");
            t("re-aim burn", "réajustement");
            t("Re-aim burn", "Réajustement");
            t("correction after the escape", "correction après la sortie");
            t("approach correction", "correction d'approche");
            t("arrival", "arrivée");
            t("no burn", "sans poussée");
            t("no plan", "aucun plan");

            // Readout
            t("Departure: {0}", "Départ : {0}");
            t("Departure: {0}, in {1}", "Départ : {0}, dans {1}");
            t("Departure: {0}, now", "Départ : {0}, maintenant");
            t("{0}: {1} m/s, {2}", "{0} : {1} m/s, {2}");
            t("● {0}: {1} m/s, {2}", "● {0} : {1} m/s, {2}");
            t("○ {0}: {1} m/s, {2}", "○ {0} : {1} m/s, {2}");
            t("Via {0}", "Via {0}");
            t("Trip: {0}, arrival {1}", "Trajet : {0}, arrivée {1}");
            t("Total {0} m/s, reserve included ({1} m/s)", "Total {0} m/s, réserve comprise ({1} m/s)");
            t("Total {0} m/s, reserve included ({1} m/s); the vessel has {2} m/s", "Total {0} m/s, réserve comprise ({1} m/s) ; le vaisseau a {2} m/s");
            t("Margin: {0} m/s left at the arrival", "Marge : {0} m/s restants à l'arrivée");
            t("Margin: short by {0} m/s", "Marge : il manque {0} m/s");
            t("Stage {0}: {1} m/s, not needed", "Étage {0} : {1} m/s, inutile");
            t("Stage {0}: {1} m/s, not needed. Stage it by hand: it drops {2}", "Étage {0} : {1} m/s, inutile. À larguer à la main : il emporte {2}");
            t("Stage {0}: {1} m/s, pays the {2}. Stage it by hand: it drops {3}", "Étage {0} : {1} m/s, pour : {2}. À larguer à la main : il emporte {3}");
            t("The Δv from stage {0} on needs you to stage by hand: the mod does not fire a stage that drops {1}.",
              "Le Δv à partir de l'étage {0} demande un largage à la main : le mod ne déclenche pas un étage qui emporte {1}.");
            t("The {0} should last about {1}, more than {2} % of the orbit period ({3}): the closed loop corrects, but expect a larger error.",
              "{0} : environ {1}, plus de {2} % de la période ({3}). La boucle fermée corrige, mais l'erreur sera plus grande.");
            t("The target {0} is not among the game's bodies: choose it again.", "La cible {0} n'est pas parmi les corps du jeu : rechoisissez-la.");
            t("{0} is the star: choose a planet or a moon.", "{0} est l'étoile : choisissez une planète ou une lune.");
            t("The Pe must be above the surface.", "Le Pé doit être au-dessus de la surface.");
            t("The Ap cannot be lower than the Pe.", "L'Ap ne peut pas être sous le Pé.");
            t("The inclination must be between 0° and 180°.", "L'inclinaison doit être entre 0° et 180°.");
            t("Max trip duration: \"{0}\" is not a number of days above 0 (leave it empty for no limit).",
              "Durée max : « {0} » n'est pas un nombre de jours positif (laissez vide pour ne pas limiter).");
            t("The target is the body you are orbiting.", "La cible est le corps autour duquel vous êtes.");
            t("No window within the maximum trip duration.", "Aucune fenêtre dans la durée max.");
            t("Capture orbit below the atmosphere or terrain of {0}.", "Orbite de capture sous l'atmosphère ou le relief de {0}.");
            t("Your orbit passes below the atmosphere or terrain of {0}: raise its periapsis first.",
              "Votre orbite passe sous l'atmosphère ou le relief de {0} : relevez d'abord son périapside.");
            t("Child to parent", "De la lune vers la planète");
            t("Child to ancestor", "Vers un corps parent");
            t("Parent to child", "De la planète vers une lune");
            t("Parent to descendant", "Vers un corps descendant");
            t("Siblings", "Corps voisins");
            t("Different branches", "Systèmes différents");
            t("In the target's SOI", "Dans la SOI de la cible");
            t("solved in flight, skipped under 1 m/s", "calculé en vol, sauté sous 1 m/s");
            t("Invalid vessel state.", "Situation du vaisseau non valide.");
            t("Correction after leaving {0}: aims {1} ({2})", "Correction après la sortie de {0} : vise {1} ({2})");
            t("the {0} encounter", "la rencontre avec {0}");
            t("the {0} periapsis at {1} km", "le périapside de {0} à {1} km");
            t("the {0} periapsis at {1} km and an inclination of {2}°", "le périapside de {0} à {1} km et une inclinaison de {2}°");
            t("the departure {0} orbit(s) earlier could not be flown ({1})", "départ {0} orbite(s) plus tôt impossible ({1})");
            t("avoids the {0} SOI, +{1} m/s", "évite la SOI de {0}, +{1} m/s");
            t("Departure moved {0} orbit(s) later: {1}", "Départ repoussé de {0} orbite(s) : {1}");
            t("The departure crosses the {0} SOI, which the plan does not include: expect a large correction, or plan again later.",
              "Le départ traverse la SOI de {0}, non prévue : attendez une grosse correction, ou recalculez plus tard.");

            // Cases
            t("The departure from {0} cannot be flown as planned: {1}.", "Le départ de {0} ne peut pas être volé comme prévu : {1}.");
            t("The escape from {0} would bring the {1} periapsis below its atmosphere or terrain ({2} km).",
              "La sortie de {0} mettrait le périapside autour de {1} sous l'atmosphère ou le relief ({2} km).");
            t("Capture at the {0} periapsis ({1} km) into a {2} × {3} km orbit", "Capture au périapside de {0} ({1} km) sur une orbite {2} × {3} km");
            t("Capture at the {0} periapsis ({1} km) into a {2} × {3} km orbit; the corrections first move the periapsis there from {4} km",
              "Capture au périapside de {0} ({1} km) sur une orbite {2} × {3} km ; les corrections y amènent d'abord le périapside depuis {4} km");
            t("Transfer burn to {0}: {1} h of flight", "Poussée de transfert vers {0} : {1} h de vol");
            t("Departure burn also turns the plane by {0}° (cheaper than a separate plane change)",
              "La poussée de départ tourne aussi le plan de {0}° (moins cher qu'un changement de plan séparé)");
            t("The transfer to {0} would hit {1}.", "Le transfert vers {0} percuterait {1}.");
            t("The transfer to {0} would pass below the atmosphere or terrain of {1}.", "Le transfert vers {0} passerait sous l'atmosphère ou le relief de {1}.");
            t("The transfer burn does not reach {0}.", "La poussée de transfert n'atteint pas {0}.");
            t("Departure could not be aimed at the arrival periapsis at {0}: the corrections will do it.",
              "Impossible de viser le périapside d'arrivée à {0} au départ : les corrections le feront.");
            t("No way found out of {0} from {1}.", "Aucune sortie de {0} trouvée depuis {1}.");
            t("Burn at the {0} periapsis ({1} km), reached by escaping {2} into a {3} × {4} km orbit, to leave {5} at {6} m/s excess (Oberth): no direct escape from {7} reaches it",
              "Poussée au périapside de {0} ({1} km), atteint en sortant de {2} sur une orbite {3} × {4} km, pour quitter {5} avec {6} m/s d'excès (Oberth) : aucune sortie directe de {7} n'y arrive");
            t("Burn at the {0} periapsis ({1} km), reached by escaping {2} into a {3} × {4} km orbit, to leave {5} at {6} m/s excess (Oberth): saves {7} m/s against escaping {8} directly",
              "Poussée au périapside de {0} ({1} km), atteint en sortant de {2} sur une orbite {3} × {4} km, pour quitter {5} avec {6} m/s d'excès (Oberth) : {7} m/s économisés par rapport à une sortie directe de {8}");
            t("Re-aim the {0} exit at {1} m/s excess, straight from the {2} escape", "Réajuster la sortie de {0} à {1} m/s d'excès, dès la sortie de {2}");
            t("Re-aim the {0} exit at {1} m/s excess, straight from the {2} escape: saves {3} m/s against a burn at a low {4} periapsis",
              "Réajuster la sortie de {0} à {1} m/s d'excès, dès la sortie de {2} : {3} m/s économisés par rapport à une poussée au périapside bas de {4}");
            t("Orbit change first: lower the periapsis to {0} km ({1} m/s), then make the departure burn there (Oberth): {2} m/s in all against {3} m/s from your orbit as it is, which saves {4} m/s",
              "D'abord changer d'orbite : abaisser le périapside à {0} km ({1} m/s), puis y faire la poussée de départ (Oberth) : {2} m/s au total contre {3} m/s depuis l'orbite actuelle, soit {4} m/s économisés");
            t("Orbit change first: lower the periapsis to {0} km ({1} m/s), then make the departure burn there (Oberth): no departure from your orbit as it is works",
              "D'abord changer d'orbite : abaisser le périapside à {0} km ({1} m/s), puis y faire la poussée de départ (Oberth) : aucun départ depuis l'orbite actuelle ne marche");
            t("The departure would pass below the atmosphere or terrain of {0}.", "Le départ passerait sous l'atmosphère ou le relief de {0}.");
            t("Departure burn: leave {0} at {1} m/s excess, into the {2} SOI", "Poussée de départ : quitter {0} avec {1} m/s d'excès, vers la SOI de {2}");
            t("the {0} escape does not leave the vessel in orbit of {1}", "la sortie de {0} ne laisse pas le vaisseau en orbite de {1}");
            t("no burn in orbit of {0} reaches the required excess ({1})", "aucune poussée autour de {0} n'atteint l'excès requis ({1})");
            t("Set the {0} periapsis to {1} km for the burn there (re-planned on entering the {2} SOI)",
              "Mettre le périapside de {0} à {1} km pour la poussée (recalculé à l'entrée dans la SOI de {2})");
            t("no burn on entering {0} reaches the required excess", "aucune poussée à l'entrée de {0} n'atteint l'excès requis");
            t("{0} (re-planned on entering the {1} SOI)", "{0} (recalculé à l'entrée dans la SOI de {1})");
            t("the path hits {0}", "la trajectoire percute {0}");
            t("the path passes below the atmosphere or terrain of {0}", "la trajectoire passe sous l'atmosphère ou le relief de {0}");
            t("the path enters the {0} SOI", "la trajectoire entre dans la SOI de {0}");
            t("it leaves {0} at {1} m/s, {2}° off, instead of {3} m/s", "elle quitte {0} à {1} m/s, avec {2}° d'écart, au lieu de {3} m/s");
            t("the path does not leave {0} in time", "la trajectoire ne quitte pas {0} à temps");
            t("the path does not leave {0}", "la trajectoire ne quitte pas {0}");
            t("Capture at the {0} periapsis ({1} km), arriving at {2} m/s excess, into a {3} × {4} km orbit",
              "Capture au périapside de {0} ({1} km), arrivée à {2} m/s d'excès, sur une orbite {3} × {4} km");
            t("the {0} arrival is aimed straight at {1}", "l'arrivée à {0} vise directement {1}");
            t("the {0} arrival is aimed straight at {1}: an estimated {2} m/s less than a capture into a low {3} orbit first",
              "l'arrivée à {0} vise directement {1} : environ {2} m/s de moins qu'une capture préalable en orbite basse de {3}");
            t("Correction on entering the {0} SOI: aims {1}; {2} ({3})", "Correction à l'entrée dans la SOI de {0} : vise {1} ; {2} ({3})");
            t("It aims the {0} periapsis at the {1} orbit ({2} km): {3}", "Elle vise le périapside de {0} sur l'orbite de {1} ({2} km) : {3}");
            t("no direct arrival works", "aucune arrivée directe ne marche");
            t("an estimated {0} m/s less than arriving at {1} directly", "environ {0} m/s de moins qu'une arrivée directe à {1}");
            t("arriving at {0} directly would cost more once the {1} phasing is counted", "arriver directement à {0} coûterait plus en comptant le phasage avec {1}");
            t("Capture into a low {0} orbit ({1} km), arriving at {2} m/s excess, then a leg from there to {3}: {4}",
              "Capture en orbite basse de {0} ({1} km), arrivée à {2} m/s d'excès, puis une étape vers {3} : {4}");
            t("{0} (estimated: re-planned from the orbit reached)", "{0} (estimé : recalculé depuis l'orbite atteinte)");
            t("Estimated from the planned path: {0} m/s for the {1} phasing", "Estimé d'après la trajectoire prévue : {0} m/s pour le phasage avec {1}");

            // Existing encounter, in the target
            t("Correct the existing encounter", "Corriger la rencontre existante");
            t("existing encounter: no correction within the limit", "rencontre existante : aucune correction dans la limite");
            t("existing encounter: the best correction misses the periapsis by {0} km", "rencontre existante : la meilleure correction rate le périapside de {0} km");
            t("Correct the existing encounter with {0}: about {1} m/s now, solved again from the actual orbit (cheaper than a new transfer)",
              "Corriger la rencontre avec {0} : environ {1} m/s maintenant, recalculé depuis l'orbite actuelle (moins cher qu'un nouveau transfert)");
            t("Mid-course correction: aims {0} ({1})", "Correction à mi-course : vise {0} ({1})");
            t("Approach correction: sets {0}, the arrival plane included ({1})", "Correction d'approche : règle {0}, plan d'arrivée compris ({1})");
            t("existing encounter: correction {0} m/s, capture {1} m/s, total {2} m/s", "rencontre existante : correction {0} m/s, capture {1} m/s, total {2} m/s");
            t("Correcting the existing encounter would cost {0} m/s; the new transfer costs {1} m/s.",
              "Corriger la rencontre existante coûterait {0} m/s ; le nouveau transfert coûte {1} m/s.");
            t("A new transfer would cost {0} m/s; correcting the existing encounter costs {1} m/s.",
              "Un nouveau transfert coûterait {0} m/s ; corriger la rencontre existante coûte {1} m/s.");
            t("Already in the {0} SOI: {1}", "Déjà dans la SOI de {0} : {1}");
            t("Already in the requested orbit around {0}.", "Déjà sur l'orbite demandée autour de {0}.");
            t("{0}: {1} × {2} km (the Orbit tab's plan, the vessel being in the {3} SOI)", "{0} : {1} × {2} km (plan de l'onglet Orbite, le vaisseau étant dans la SOI de {3})");

            // Gravity assists
            t("No gravity assist: {0}.", "Pas d'assistance gravitationnelle : {0}.");
            t("unknown flyby body", "corps de survol inconnu");
            t("the vessel is not in a closed orbit of another branch", "le vaisseau n'est pas sur une orbite fermée d'un autre système");
            t("the case is {0}", "le cas est « {0} »");
            t("{0} is not a body on the way around {1}", "{0} n'est pas un corps sur la route autour de {1}");
            t("{0} is not a moon of {1}", "{0} n'est pas une lune de {1}");
            t("refused ({0})", "refusé ({0})");
            t("no flyby of {0} above its atmosphere or terrain gives the excess wanted", "aucun survol de {0} au-dessus de l'atmosphère ou du relief ne donne la vitesse voulue");
            t("the flyby hits {0}", "le survol percute {0}");
            t("the path does not leave {0} after the flyby", "la trajectoire ne quitte pas {0} après le survol");
            t("bad candidate dates", "dates impossibles");
            t("No transfer found to {0}.", "Aucun transfert trouvé vers {0}.");
            t("The cruise does not reach {0}.", "La croisière n'atteint pas {0}.");
            t("Gravity assist via {0}: see the flyby step", "Assistance via {0} : voir l'étape de survol");
            t("Departure could not be aimed at the {0} flyby periapsis: the corrections will do it.",
              "Impossible de viser le périapside du survol de {0} au départ : les corrections le feront.");
            t("The flyby of {0} would pass below its atmosphere or terrain ({1} km).", "Le survol de {0} passerait sous l'atmosphère ou le relief ({1} km).");
            t("No transfer found from {0} to {1}.", "Aucun transfert trouvé de {0} à {1}.");
            t("The flyby of {0} cannot be flown as planned: {1}.", "Le survol de {0} ne peut pas être volé comme prévu : {1}.");
            t("{=0} via {1}", "{0} via {1}");
            t("powered: {0} m/s at the periapsis", "avec poussée : {0} m/s au périapside");
            t("Flyby of {0} at {1} km: turns the path by {2}° toward {3}, powered: {4} m/s at the periapsis. The corrections before it aim at its periapsis and plane; the ones after it aim at {5}",
              "Survol de {0} à {1} km : dévie de {2}° vers {3}, avec {4} m/s au périapside. Les corrections avant visent son périapside et son plan ; celles d'après visent {5}");
            t("Flyby of {0} at {1} km: turns the path by {2}° toward {3}, no burn. The corrections before it aim at its periapsis and plane; the ones after it aim at {4}",
              "Survol de {0} à {1} km : dévie de {2}° vers {3}, sans poussée. Les corrections avant visent son périapside et son plan ; celles d'après visent {4}");
            t("Leave the {0} SOI", "Sortir de la SOI de {0}");
            t("Correction after the {0} flyby: aims {1} ({2})", "Correction après le survol de {0} : vise {1} ({2})");
            t("Estimated from the planned flyby: {0} m/s", "Estimé d'après le survol prévu : {0} m/s");
            t("the route {0} is the plain search", "la route {0} est la recherche simple");
            t("Planned from the {0} SOI exit, in {1}: the path until then is flown as it is.", "Calculé depuis la sortie de la SOI de {0}, dans {1} : jusque-là, la trajectoire est gardée.");
            t("the vessel is not cruising", "le vaisseau n'est pas en croisière");
            t("the vessel does not cruise around {0} toward {1}", "le vaisseau ne croise pas autour de {0} vers {1}");
            t("the {0} flyby is not ahead", "le survol de {0} est passé");
            t("no flyby of {0} is reachable from here", "aucun survol de {0} n'est atteignable d'ici");
            t("no path from here to {0}", "aucune route d'ici vers {0}");
            t("the corrected cruise does not reach {0}", "la croisière corrigée n'atteint pas {0}");
            t("Correction now: re-aims the cruise at the {0} flyby ({1} m/s, re-planned from the actual path)",
              "Correction maintenant : réajuste la croisière vers le survol de {0} ({1} m/s, recalculée depuis la trajectoire)");
            t("Correction after leaving {0}", "Correction après la sortie de {0}");
            t("Correction after the re-aim", "Correction après le réajustement");
            t("the vessel is not in the {0} SOI", "le vaisseau n'est pas dans la SOI de {0}");
            t("the vessel is already at the target", "le vaisseau est déjà à la cible");
            t("no {0} flyby periapsis ahead", "plus de périapside de survol de {0} devant");
            t("The {0} flyby periapsis is below its atmosphere or terrain ({1} km): correct it first.",
              "Le périapside du survol de {0} est sous l'atmosphère ou le relief ({1} km) : corrigez-le d'abord.");
            t("the planned arrival is behind", "l'arrivée prévue est passée");
            t("no burn at the {0} periapsis reaches {1}", "aucune poussée au périapside de {0} n'atteint {1}");
            t("No moon to fly by around {0}.", "Aucune lune à survoler autour de {0}.");
            t("a departure flyby needs the vessel around a child of {0}", "un survol de départ demande le vaisseau autour d'une lune de {0}");
            t("No flyby of {0} on the way out of {1} clears the atmospheres or terrains.", "Aucun survol de {0} en quittant {1} n'évite les atmosphères ou le relief.");
            t("The injection toward {0} does not reach it.", "L'injection vers {0} ne l'atteint pas.");
            t("The flyby of {0} would pass below its terrain ({1} km).", "Le survol de {0} passerait sous son relief ({1} km).");
            t("No path out of {0} through {1}.", "Aucune sortie de {0} par {1}.");
            t("The flyby of {0} cannot be flown: {1}.", "Le survol de {0} est impossible : {1}.");
            t("No burn after the {0} flyby leaves {1} at the excess wanted.", "Aucune poussée après le survol de {0} ne quitte {1} à la vitesse voulue.");
            t("Injection toward {0} ({1} h of flight), for a flyby on the way out of {2}", "Injection vers {0} ({1} h de vol), pour un survol en quittant {2}");
            t("Correction after the injection", "Correction après l'injection");
            t("no direct departure to compare with", "aucun départ direct pour comparer");
            t("{0} m/s less than a direct departure", "{0} m/s de moins qu'un départ direct");
            t("{0} m/s more than a direct departure", "{0} m/s de plus qu'un départ direct");
            t("Flyby of {0} at {1} km on the way out of {2}: {3}, powered: {4} m/s", "Survol de {0} à {1} km en quittant {2} : {3}, avec {4} m/s");
            t("Re-aim after the {0} flyby: leave {1} at {2} m/s excess", "Réajustement après le survol de {0} : quitter {1} avec {2} m/s d'excès");
            t("Flyby of {0} at {1} km on the way out of {2}: {3}{4}", "Survol de {0} à {1} km en quittant {2} : {3}{4}");

            // Departure planner, flyby model
            t("Invalid departure state.", "Situation de départ non valide.");
            t("No excess velocity requested.", "Aucune vitesse d'excès demandée.");
            t("Not in a closed orbit.", "Pas sur une orbite fermée.");
            t("Orbit plane change first: the departure direction is {0}° out of your orbit plane, and no single burn reaches it",
              "D'abord changer de plan : la direction de départ est à {0}° du plan de l'orbite, hors de portée d'une seule poussée");
            t("Orbit plane change first: the departure direction is {0}° out of your orbit plane, which saves {1} m/s",
              "D'abord changer de plan : la direction de départ est à {0}° du plan de l'orbite, ce qui économise {1} m/s");
            t("No departure burn found for this excess velocity.", "Aucune poussée de départ trouvée pour cette vitesse.");
            t("no plane: in and out excess aligned", "pas de plan : vitesses d'arrivée et de départ alignées");
            t("turn {0}° above the {1}° possible over the floor", "virage de {0}° au-delà des {1}° possibles au plus bas");
            t("turn {0}° too small: the periapsis would be beyond half the SOI", "virage de {0}° trop faible : le périapside serait au-delà de la moitié de la SOI");

            // Bodies, snapshot, launch window, parking plane
            t("The game lists no celestial body.", "Le jeu ne liste aucun corps céleste.");
            t("Cannot read the game's bodies: {0}: {1}", "Impossible de lire les corps du jeu : {0} : {1}");
            t("The vessel's reference body is not in the game's body list.", "Le corps de référence du vaisseau n'est pas dans la liste du jeu.");
            t("Cannot read the vessel: {0}: {1}", "Impossible de lire le vaisseau : {0} : {1}");
            t("Launch window: invalid body, site or orbit.", "Fenêtre de tir : corps, site ou orbite non valide.");
            t("Launch window: no target plane.", "Fenêtre de tir : pas de plan visé.");
            t("Launch window: the launch site is at a pole.", "Fenêtre de tir : le site de lancement est au pôle.");
            t("No launch window within the horizon.", "Aucune fenêtre de tir dans l'horizon.");
            t("Launch window: the body's rotation axis is not the frame's z axis.", "Fenêtre de tir : l'axe de rotation du corps n'est pas l'axe z du repère.");
            t("Parking orbit: invalid radius or time.", "Orbite d'attente : rayon ou instant non valide.");
            t("the {0} orbit plane", "le plan orbital de {0}");
            t("equatorial: the transfer needs no particular plane", "équatoriale : le transfert n'exige pas de plan particulier");
            t("equatorial: no transfer was found from a plane holding the departure", "équatoriale : aucun transfert depuis un plan contenant le départ");
            t("it holds the departure asymptote (declination {0}°)", "il contient l'asymptote de départ (déclinaison {0}°)");
            t("it holds the departure asymptote (declination {0}°) and the site's latitude ({1}°) allows no lower one",
              "il contient l'asymptote de départ (déclinaison {0}°) et la latitude du site ({1}°) ne permet pas plus bas");
            t("Parking orbit {0} km, inclination {1}°: {2}.", "Orbite d'attente à {0} km, inclinaison {1}° : {2}.");
            t("Transfer window at UT {0}, {1} m/s.", "Fenêtre de transfert à UT {0}, {1} m/s.");

            // Budget, staging guard
            t("not a step index", "indice d'étape non valide");
            t("The stages left at the arrival have {0} m/s, the capture needs {1} m/s.", "Les étages restants à l'arrivée ont {0} m/s, la capture en demande {1}.");
            t("Not enough Δv: needs {0} m/s, the vessel has {1} m/s.", "Pas assez de Δv : {0} m/s nécessaires, le vaisseau en a {1}.");
            t("Not enough Δv: needs {0} m/s, the vessel has {1} m/s. Per stage: {2}.", "Pas assez de Δv : {0} m/s nécessaires, le vaisseau en a {1}. Par étage : {2}.");
            t("Per stage: {0}.", "Par étage : {0}.");
            t("No stage has Δv.", "Aucun étage n'a de Δv.");

            // Resume, plan file
            t("plan no longer matches the vessel: re-plan", "le plan ne correspond plus au vaisseau : recalcul");
            t("the plan file is empty", "le fichier du plan est vide");
            t("the body {0} no longer exists", "le corps {0} n'existe plus");
            t("the vessel orbits {0}, which the plan to {1} does not pass through", "le vaisseau orbite {0}, que le plan vers {1} ne traverse pas");
            t("the plan is already done", "le plan est déjà terminé");
            t("the game is {0} earlier than when the plan was saved (an older save was loaded)",
              "le jeu est {0} plus tôt qu'à l'enregistrement du plan (ancienne sauvegarde chargée)");
            t("the orbit around {0} differs from the plan by {1} % in energy", "l'orbite autour de {0} s'écarte du plan de {1} % en énergie");
            t("{0} (burned by hand?)", "{0} (poussée faite à la main ?)");
            t("{0}, with no step left to fix it", "{0}, sans étape restante pour corriger");
            t("the {0} burn was due {1} ago", "la poussée « {0} » était prévue il y a {1}");
            t("{0} min", "{0} min");
            t("Resume plan to {0} (next: {1})", "Reprendre le plan vers {0} (ensuite : {1})");
            t("Resume plan to {0} (next: {1}), stopped by a failure", "Reprendre le plan vers {0} (ensuite : {1}), arrêté par un échec");
            t("Resume plan to {0} (next: {1}). It will be planned again: {2}", "Reprendre le plan vers {0} (ensuite : {1}). Il sera recalculé : {2}");
            t("Resume plan to {0} (next: {1}), stopped by a failure. It will be planned again: {2}",
              "Reprendre le plan vers {0} (ensuite : {1}), arrêté par un échec. Il sera recalculé : {2}");
            t("In orbit of {0}: {1} × {2} km, {3}°", "En orbite de {0} : {1} × {2} km, {3}°");
            t("Capture failed: you will fly past {0}", "Capture ratée : vous allez dépasser {0}");

            // Corrections, SOI
            t("Correction {0}: no burn under {1} m/s (the mod's safety limit for one correction) reaches {2} from here; planning again from the current orbit",
              "Correction {0} : aucune poussée sous {1} m/s (limite de sécurité du mod) n'atteint {2} d'ici ; recalcul depuis l'orbite actuelle");
            t("correcting the current path to {0} is not possible within {1} m/s", "corriger la trajectoire vers {0} est impossible sous {1} m/s");
            t("correcting the current path to {0} costs {1} m/s", "corriger la trajectoire vers {0} coûte {1} m/s");
            t("no new transfer was found", "aucun nouveau transfert trouvé");
            t("a new transfer costs {0} m/s", "un nouveau transfert coûte {0} m/s");
            t("Options: {0}; {1}. Press Start to fly the new transfer.", "Options : {0} ; {1}. Appuyez sur Démarrer pour voler le nouveau transfert.");
            t("the best correction found ({0} m/s) would bring the periapsis to {1} km (radius), below the atmosphere or terrain at {2} km",
              "la meilleure correction ({0} m/s) mettrait le périapside à {1} km (rayon), sous l'atmosphère ou le relief à {2} km");
            t("the best correction found ({0} m/s) misses the wanted periapsis by {1} km (more than {2} km)",
              "la meilleure correction ({0} m/s) rate le périapside voulu de {1} km (plus de {2} km)");

            // Pilot status
            t("The active vessel changed: transfer stopped. Switch back to it to resume.", "Le vaisseau actif a changé : transfert arrêté. Revenez dessus pour reprendre.");
            t("Waiting for the SOI change...", "Attente du changement de SOI...");
            t("SOI change in {0}", "Changement de SOI dans {0}");
            t("arrival in {0}", "arrivée dans {0}");
            t("Next: {0} (warp yourself; the next node comes when the vessel is in the right SOI).",
              "Ensuite : {0} (faites le warp vous-même ; le nœud suivant arrive dans la bonne SOI).");
            t("Waiting: {0}.", "En attente : {0}.");
            t("cannot read the game: {0}", "impossible de lire le jeu : {0}");
            t("the {0} cannot be computed from the actual orbit ({1})", "{0} : impossible à calculer depuis l'orbite actuelle ({1})");
            t("no periapsis ahead around {0}", "plus de périapside autour de {0}");
            t("the capture cannot be computed ({0})", "capture impossible à calculer ({0})");
            t("no flyby periapsis ahead around {0}", "plus de périapside de survol autour de {0}");
            t("the flyby burn cannot be computed ({0})", "poussée de survol impossible à calculer ({0})");
            t("the {0} flyby periapsis ({1} km) is below its atmosphere or terrain", "le périapside du survol de {0} ({1} km) est sous l'atmosphère ou le relief");
            t("the {0} flyby periapsis ({1} km) is below its atmosphere or terrain ({2} km): raise it by hand (radial out), then Resume",
              "le périapside du survol de {0} ({1} km) est sous l'atmosphère ou le relief ({2} km) : relevez-le à la main (radial sortant), puis Reprendre");
            t("The {0} lasts {1}, more than {2} % of the orbit period ({3}): the closed loop corrects, but expect a larger error.",
              "{0} : dure {1}, plus de {2} % de la période ({3}). La boucle fermée corrige, mais l'erreur sera plus grande.");
            t("after the {0} crossed an SOI", "après que {0} a changé de SOI");
            t("unknown (SOI changed)", "inconnu (SOI changée)");
            t("after the {0}", "après {0}");
            t("correction {0}: in the {1} SOI past its periapsis, on a path that leaves it", "correction {0} : dans la SOI de {1}, périapside passé, sur une trajectoire sortante");
            t("Correction {0}: solving...", "Correction {0} : calcul...");
            t("correction {0}: the solve failed ({1})", "correction {0} : calcul raté ({1})");
            t("correction {0}: the solve is too slow for its burn time", "correction {0} : calcul trop lent pour l'heure de la poussée");
            t("Correction {0}: {1}; planning again from the current orbit", "Correction {0} : {1} ; recalcul depuis l'orbite actuelle");
            t("after correction {0}, the Δv no longer fits: {1}", "après la correction {0}, le Δv ne suffit plus : {1}");
            t("cannot read the game for the leg re-plan: {0}", "impossible de lire le jeu pour recalculer l'étape : {0}");
            t("Leg {0}: planning from the orbit reached...", "Étape {0} : calcul depuis l'orbite atteinte...");
            t("leg {0} cannot be planned from the orbit reached: {1}", "étape {0} impossible à calculer depuis l'orbite atteinte : {1}");
            t("leg {0}: {1}", "étape {0} : {1}");
            t("Leg {0}: the re-aim burn in {1} uses its planned vector; the next correction absorbs the difference.",
              "Étape {0} : le réajustement dans {1} utilise le vecteur prévu ; la correction suivante absorbera l'écart.");
            t("Planning the orbit at {0} from the current path...", "Calcul de l'orbite autour de {0} depuis la trajectoire...");
            t("no orbit at {0} can be planned from the current path: {1}", "aucune orbite autour de {0} calculable depuis la trajectoire : {1}");
            t("the orbit at {0}: {1}", "l'orbite autour de {0} : {1}");
            t("Fly the node for the {0} ({1} m/s), then remove it: the next step is planned from the orbit reached.",
              "Volez le nœud : {0} ({1} m/s), puis supprimez-le ; l'étape suivante partira de l'orbite atteinte.");
            t("Fly the node for the {0} ({1} m/s, {2}), then remove it: the next step is planned from the orbit reached.",
              "Volez le nœud : {0} ({1} m/s, {2}), puis supprimez-le ; l'étape suivante partira de l'orbite atteinte.");
            t("The node for the {0} was removed without being flown. Resume makes it again.", "Le nœud ({0}) a été supprimé sans être volé. Reprendre le recrée.");
            t("the {0} encounter passed outside its SOI (closest about {1} km altitude, SOI {2} km)",
              "la rencontre avec {0} a manqué sa SOI (au plus près vers {1} km d'altitude, SOI {2} km)");
            t("the vessel turns back toward {0} at {1} km: the planned SOI exit did not happen", "le vaisseau retourne vers {0} à {1} km : la sortie de SOI prévue n'a pas eu lieu");
            t("Inside our SOI radius of {0}: waiting for the game to switch.", "Dans le rayon de SOI de {0} : attente du changement par le jeu.");
            t("Past our SOI radius of {0}: waiting for the game to switch.", "Au-delà du rayon de SOI de {0} : attente du changement par le jeu.");
            t("SOI {0} late: {1} km to go at {2} m/s.", "SOI de {0} en retard : encore {1} km à {2} m/s.");
            t("after the orbit changed at the physics switch", "après le changement d'orbite au passage en physique");
            t("Plan again from the Transfer tab.", "Recalculez depuis l'onglet Transfert.");
            t("after the capture the vessel is not in a closed orbit of {0} ({1})", "après la capture, le vaisseau n'est pas en orbite fermée de {0} ({1})");
            t("Encounter with {0}: {1}", "Rencontre avec {0} : {1}");
            t("the planned SOI change is late", "le changement de SOI prévu est en retard");
            t("the next body", "le corps suivant");
            t("the {0} SOI was not reached", "la SOI de {0} n'a pas été atteinte");
            t("the {0} SOI was not reached (the plan gives no time for it)", "la SOI de {0} n'a pas été atteinte (pas d'heure dans le plan)");
            t("the planned SOI exit from {0} did not happen by UT {1}", "la sortie de la SOI de {0} n'a pas eu lieu à UT {1}");
            t("the planned SOI change into {0} did not happen by UT {1}", "l'entrée dans la SOI de {0} n'a pas eu lieu à UT {1}");
            t("the {0} SOI was not reached by UT {1}", "la SOI de {0} n'a pas été atteinte à UT {1}");
            t("Transfer stopped: {0}.", "Transfert arrêté : {0}.");
            t("{0}: Pe {1} km, Ap {2} km, inclination {3}°", "{0} : Pé {1} km, Ap {2} km, inclinaison {3}°");
            t("{0}: Pe {1} km, e {2}, inclination {3}°", "{0} : Pé {1} km, e {2}, inclinaison {3}°");
            t("Stopped by a vessel or scene change. Resume continues from the actual state.",
              "Arrêté par un changement de vaisseau ou de scène. Reprendre continue depuis la situation actuelle.");
            t("Searching for a transfer to {0}...", "Recherche d'un transfert vers {0}...");
            t("{0}: {1} m/s, departure in {2}, trip {3}.", "{0} : {1} m/s, départ dans {2}, trajet {3}.");
            t("Plan a transfer first.", "Planifiez d'abord un transfert.");
            t("Cannot start: {0}", "Démarrage impossible : {0}");
            t("The vessel is no longer around the body of the plan: plan again.", "Le vaisseau n'est plus autour du corps du plan : recalculez.");
            t("The plan is out of date (its {0} was due {1} ago): plan again.", "Le plan est périmé ({0} : il y a {1}) : recalculez.");
            t("The vessel no longer matches the plan ({0}): plan again.", "Le vaisseau ne correspond plus au plan ({0}) : recalculez.");
            t("Stopped. Resume continues from the actual state.", "Arrêté. Reprendre continue depuis la situation actuelle.");
            t("Planning the transfer to {0} again from the actual state...", "Nouveau calcul du transfert vers {0} depuis la situation actuelle...");
            t("Planning the transfer to {0} again, gravity assists included...", "Nouveau calcul du transfert vers {0}, assistances comprises...");
            t("Planning the gravity assist via {0} again from the actual state...", "Nouveau calcul de l'assistance via {0} depuis la situation actuelle...");
            t("The gravity assist via {0} cannot be kept from here ({1}): planned again without it.",
              "L'assistance via {0} ne tient plus d'ici ({1}) : recalculé sans elle.");
            t("Past the {0} flyby: planning the transfer to {1} again from the {2} SOI exit...",
              "Survol de {0} passé : nouveau calcul du transfert vers {1} depuis la sortie de la SOI de {2}...");
            t("Correcting the current path to {0} failed before", "La correction de la trajectoire vers {0} a déjà échoué");
            t("Correcting the current path to {0} (up to {1} m/s)...", "Correction de la trajectoire vers {0} (jusqu'à {1} m/s)...");
            t("Correcting the current path to {0} is not possible within {1} m/s", "Impossible de corriger la trajectoire vers {0} sous {1} m/s");
            t("Saved plan cancelled.", "Plan enregistré supprimé.");
            t("Prepare only: the next node comes next.", "Préparation seule : le nœud suivant arrive.");
            t("Transfer started.", "Transfert lancé.");
            t("the game is integrating a burn under warp", "le jeu calcule une poussée en warp");
            t("not ready", "pas prêt");
            t("Internal error: {0}: {1}", "Erreur interne : {0} : {1}");
            t("the search failed: {0}", "la recherche a échoué : {0}");
            t("The search failed: {0}", "La recherche a échoué : {0}");
            t("The saved plan cannot be read ({0}): cancel it to plan again.", "Le plan enregistré est illisible ({0}) : supprimez-le pour recalculer.");
            t("Saved plan to {0}: reading the vessel...", "Plan enregistré vers {0} : lecture du vaisseau...");

            // Transfer + rendezvous chain
            t("Stop the transfer before planning another one.", "Arrêtez le transfert avant d'en calculer un autre.");
            t("Planning the transfer to {0} and the rendezvous with {1}...", "Calcul du transfert vers {0} et du rendez-vous avec {1}...");
            t("Search cancelled.", "Recherche annulée.");
            t("The plan failed: {0}", "Le calcul a échoué : {0}");
            t("Cannot resume: {0}", "Reprise impossible : {0}");
            t("{0} The transfer goes on to the parking orbit; the Rendezvous pilot plans the rendezvous there.",
              "{0} Le transfert continue jusqu'à l'orbite d'attente ; le pilote de rendez-vous y calcule le rendez-vous.");
            t("Refused: {0}", "Refusé : {0}");
            t("plane error unknown", "écart de plan inconnu");
            t("distance unknown", "distance inconnue");
            t("plane error to {0} {1}°", "écart de plan avec {0} : {1}°");
            t("distance {0} km", "distance {0} km");
            t("no Rendezvous pilot", "pas de pilote de rendez-vous");
            t("the Rendezvous pilot refused: {0}", "le pilote de rendez-vous a refusé : {0}");
            t("the transfer", "le transfert");
            t("the plane change", "le changement de plan");
            t("the orbit change", "le changement d'orbite");
            t("the injection", "l'injection");
            t("the escape", "la sortie");
            t("the correction {0}", "la correction {0}");
            t("the capture", "la capture");
            t("the flyby", "le survol");
            t("Planning the transfer to {0} and the rendezvous with {1} again from the actual state...",
              "Nouveau calcul du transfert vers {0} et du rendez-vous avec {1} depuis la situation actuelle...");
            t("The gravity assist via {0} cannot be kept from here: planned again without it.", "L'assistance via {0} ne tient plus d'ici : recalculé sans elle.");
            t("{0} is gone: the transfer goes on to the {1} km orbit, the rendezvous will not follow.",
              "{0} a disparu : le transfert continue jusqu'à l'orbite à {1} km, sans rendez-vous.");
            t("Choose a target vessel.", "Choisissez un vaisseau cible.");
            t("The target orbits {0}, like us: use Rendezvous + dock.", "La cible orbite {0}, comme nous : utilisez Rendez-vous + amarrage.");
            t("The target orbits {0}: a rendezvous around the star is not planned.", "La cible orbite {0} : pas de rendez-vous autour de l'étoile.");
            t("The target is not on a closed orbit of {0}.", "La cible n'est pas sur une orbite fermée de {0}.");
            t("last leg", "dernière étape");
            t("closest approach", "plus proche passage");
            t("last leg, closest approach", "dernière étape, plus proche passage");
            t("Cannot predict the arrival geometry at {0}: plan the transfer in the Transfer tab, then the rendezvous there.",
              "Impossible de prévoir l'arrivée à {0} : calculez le transfert dans l'onglet Transfert, puis le rendez-vous sur place.");
            t("No rendezvous with {0} from the {1} km orbit at {2}: {3}", "Pas de rendez-vous avec {0} depuis l'orbite à {1} km autour de {2} : {3}");
            t("no phase could be planned", "aucune phase calculable");
            t("Transfer to {0} into a {1} km orbit ({2}), aimed at {3}'s plane ({4}°): {5}",
              "Transfert vers {0} sur une orbite à {1} km ({2}), visant le plan de {3} ({4}°) : {5}");
            t("{0}° left after the arrival correction ({1} m/s plane match). {2}", "{0}° restants après la correction d'arrivée ({1} m/s d'alignement). {2}");
            t("Rendezvous planned at the arrival from the actual phase: {0} to {1} m/s over {2} phases, the worst budgeted.",
              "Rendez-vous calculé à l'arrivée selon la phase réelle : {0} à {1} m/s sur {2} phases, le pire compté.");
            t("Docking reserve {0} m/s.", "Réserve d'amarrage {0} m/s.");
            t("the target's body", "le corps de la cible");
            t("Plane match left ({0})", "Alignement des plans restant ({0})");
            t("after the arrival", "après l'arrivée");
            t("{0}° between the arrival orbit and {1}'s, which the arrival cannot remove: the Rendezvous pilot's first burn (in the rendezvous below)",
              "{0}° entre l'orbite d'arrivée et celle de {1}, que l'arrivée ne peut pas annuler : première poussée du rendez-vous (ci-dessous)");
            t("Rendezvous with {0} (planned at the arrival)", "Rendez-vous avec {0} (calculé à l'arrivée)");
            t("up to {0} m/s", "jusqu'à {0} m/s");
            t("The target's phase at the arrival is not known yet: {0} to {1} m/s over {2} phases.",
              "La phase de la cible à l'arrivée n'est pas encore connue : {0} à {1} m/s sur {2} phases.");
            t("after the rendezvous", "après le rendez-vous");
            t("{0} m/s reserve", "{0} m/s de réserve");
            t("The approach to the target's free docking port, flown by the Rendezvous pilot",
              "L'approche du port libre de la cible, faite par le pilote de rendez-vous");
            t("Total {0} m/s (transfer {1}, rendezvous up to {2}, docking reserve {3}); the vessel has {4} m/s, {5} m/s left",
              "Total {0} m/s (transfert {1}, rendez-vous jusqu'à {2}, réserve d'amarrage {3}) ; le vaisseau a {4} m/s, reste {5} m/s");
            t("Total {0} m/s (transfer {1}, rendezvous up to {2}, docking reserve {3}); the vessel has {4} m/s, short by {5} m/s",
              "Total {0} m/s (transfert {1}, rendez-vous jusqu'à {2}, réserve d'amarrage {3}) ; le vaisseau a {4} m/s, il manque {5} m/s");
            t("{0} orbits {1}: Transfer + rendezvous + dock plans the transfer, the rendezvous and the docking.",
              "{0} orbite {1} : « Transfert + RDV + amarrage » calcule le transfert, le rendez-vous et l'amarrage.");
            t("the target no longer orbits {0}", "la cible n'orbite plus {0}");
            t("the vessel is in its parking orbit: choose a target in the Rendezvous tab and start the rendezvous there",
              "le vaisseau est en orbite d'attente : choisissez une cible dans l'onglet Rendez-vous et lancez-le là-bas");
            t("press Resume (Rendezvous or Transfer tab): the transfer is planned again from here, then the rendezvous follows",
              "appuyez sur Reprendre (onglet Rendez-vous ou Transfert) : le transfert est recalculé d'ici, puis le rendez-vous suit");
            t("Transfer + rendezvous with {0} stopped during {1}: {2}. Left to do: {3}",
              "Transfert + rendez-vous avec {0} arrêté pendant {1} : {2}. Reste à faire : {3}");
            t("In the parking orbit: the Rendezvous pilot takes over ({0} with {1}{2}), see the Rendezvous tab",
              "En orbite d'attente : le pilote de rendez-vous prend le relais ({0} avec {1}{2}), voir l'onglet Rendez-vous");
            t("{0} Then the rendezvous with {1}.", "{0} Puis le rendez-vous avec {1}.");

            // A saved plan that is planned again, or no longer matches.
            t("no plan or no body system", "aucun plan ou aucun système de corps");
            t("the body {0} of step {1} no longer exists", "le corps {0} de l'étape {1} n'existe plus");
            t("the target body {0} of step {1} no longer exists", "le corps visé {0} de l'étape {1} n'existe plus");
            t("the request goes from {0} to {1}, the plan from {2} to {3}", "la demande va de {0} à {1}, le plan de {2} à {3}");
            t("the vessel's body #{0} is unknown", "le corps n° {0} du vaisseau est inconnu");
            t("PlaneChange", "changement de plan");
            t("OrbitChange", "changement d'orbite");

            // "drops {0}" of the staging guard: every combination of what a stage must keep.
            string[] kept = { "a docking port", "a parachute", "the command part", "landing legs" };
            string[] gardes = { "un port d'amarrage", "un parachute", "la pièce de commande", "les pieds d'atterrissage" };
            for (int mask = 1; mask < 1 << kept.Length; mask++)
            {
                var en = new System.Collections.Generic.List<string>();
                var fr = new System.Collections.Generic.List<string>();
                for (int i = 0; i < kept.Length; i++)
                    if ((mask & (1 << i)) != 0)
                    {
                        en.Add(kept[i]);
                        fr.Add(gardes[i]);
                    }
                if (en.Count < 2) continue;
                t(Join(en, " and "), Join(fr, " et "));
            }
        }

        // The staging guard's own join: "a, b and c".
        static string Join(System.Collections.Generic.List<string> items, string last) =>
            string.Join(", ", items.GetRange(0, items.Count - 1)) + last + items[items.Count - 1];
    }
}
