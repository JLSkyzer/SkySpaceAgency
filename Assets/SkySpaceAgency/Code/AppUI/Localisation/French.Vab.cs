namespace SkySpaceAgency.AppUI.Localisation
{
    static partial class FrenchTable
    {
        // The VAB tools window and its journal. The JSON written to the files stays in English.
        static void Vab(Add t)
        {
            t("VAB tools", "Outils VAB");
            t("{0} — VAB tools", "{0} — Outils VAB");
            t("(no .json file in vab/imports or vab/exports)", "(aucun fichier .json dans vab/imports ou vab/exports)");
            t("Export", "Exporter");
            t("Writes the rocket in the VAB, and the workspace, to vab/exports as JSON.", "Écrit la fusée du VAB et l'espace de travail en JSON dans vab/exports.");
            t("Import", "Importer");
            t("Import (replaces the current rocket)", "Importer (remplace la fusée)");
            t("Reads a .json file of vab/imports or vab/exports. The workspace is saved to vab/exports first.",
              "Lit un fichier .json de vab/imports ou vab/exports. L'espace de travail est d'abord enregistré dans vab/exports.");
            t("Parts and files", "Pièces et fichiers");
            t("Dump parts", "Liste des pièces");
            t("Open folder", "Ouvrir le dossier");
            t("Put a .json file in vab/imports first (Open folder), then press Refresh.", "Placez d'abord un fichier .json dans vab/imports (Ouvrir le dossier), puis Actualiser.");
            t("Importing {0}...", "Importation de {0}...");
            t("Import stopped by an unexpected error ({0}: {1}). See the log. If the rocket changed, import the newest before_import file from vab/exports.",
              "Importation arrêtée par une erreur ({0} : {1}). Voir le journal. Si la fusée a changé, importez le dernier fichier before_import de vab/exports.");
            t("Opened {0}", "Ouvert : {0}");
            t("Cannot open the folder: {0}", "Impossible d'ouvrir le dossier : {0}");

            t("Your rocket was not changed.", "Votre fusée n'a pas été modifiée.");
            t("The VAB is not ready yet.", "Le VAB n'est pas encore prêt.");
            t("No rocket in the VAB: nothing to export.", "Aucune fusée dans le VAB : rien à exporter.");
            t("Exported to {0}", "Exporté dans {0}");
            t("Exported to {0}. Delta-v was not ready yet: export again in a moment.", "Exporté dans {0}. Le Δv n'était pas prêt : réexportez dans un instant.");
            t("Delta-v was not ready yet: export again in a moment.", "Le Δv n'était pas prêt : réexportez dans un instant.");
            t("Export failed: {0}", "Exportation ratée : {0}");
            t("Dumped {0} parts ({1} unlocked) to {2}", "{0} pièces ({1} débloquées) écrites dans {2}");
            t("Dump failed: {0}", "Liste des pièces ratée : {0}");
            t("Refused: unexpected error while {0} ({1}).", "Refusé : erreur inattendue pendant {0} ({1}).");
            t("Refused: unexpected error while {0} ({1}).{2}", "Refusé : erreur inattendue pendant {0} ({1}).{2}");
            t("The VAB was closed during the import, so nothing was restored. Your previous workspace is saved in exports/{0}: import it in the VAB if needed.",
              "Le VAB a été fermé pendant l'importation, rien n'a été restauré. L'ancien espace de travail est dans exports/{0} : importez-le au besoin.");
            t("Workspace loaded from the file", "Espace de travail chargé depuis le fichier");
            t("Main rocket of the workspace file loaded ({0} parts), without its detached assemblies",
              "Fusée principale du fichier chargée ({0} pièces), sans ses assemblages détachés");
            t("Imported as the main rocket ({0} parts)", "Importée comme fusée principale ({0} pièces)");
            t("{0}. Previous workspace saved to exports/{1}.", "{0}. Ancien espace de travail enregistré dans exports/{1}.");
            t("{0} resource value(s) lowered to capacity, first: {1}.", "{0} quantité(s) ramenée(s) à la capacité, la première : {1}.");
            t("after {0} s the VAB shows {1}", "après {0} s, le VAB montre {1}");
            t("Cannot read {0}: {1}", "Impossible de lire {0} : {1}");
            t("reading the file", "la lecture du fichier");
            t("checking the structure", "le contrôle de la structure");
            t("checking the parts", "le contrôle des pièces");
            t("checking the resources", "le contrôle des ressources");
            t("preparing the load", "la préparation du chargement");
            t("(and {0} more, see the log).", "(et {0} autres, voir le journal).");
            t("Refused: the game cannot read this assembly ({0}).", "Refusé : le jeu ne peut pas lire cet assemblage ({0}).");
            t("Refused: the game reports that this rocket uses parts not unlocked in this campaign.",
              "Refusé : cette fusée utilise des pièces non débloquées dans cette campagne.");
            t("Refused: the backup of the current rocket failed ({0}).", "Refusé : la sauvegarde de la fusée actuelle a échoué ({0}).");
            t("Import failed ({0}) and the previous rocket could not be restored. Choose exports/{1} in the list and import it.",
              "Importation ratée ({0}) et l'ancienne fusée n'a pas pu être restaurée. Choisissez exports/{1} dans la liste et importez-le.");
            t("Import failed: {0}. Your previous rocket was restored (backup: exports/{1}).",
              "Importation ratée : {0}. Votre fusée précédente a été restaurée (copie : exports/{1}).");
            t("Only the main rocket came back: detached parts may be missing, they are in the backup.",
              "Seule la fusée principale est revenue : les pièces détachées peuvent manquer, elles sont dans la copie.");
            t("the game read {0} of {1} part(s) of the workspace", "le jeu a lu {0} pièce(s) sur {1} de l'espace de travail");
            t("the game read {0} of {1} part(s) of the assembly", "le jeu a lu {0} pièce(s) sur {1} de l'assemblage");
            t("Settled", "Stabilisé");
            t("the VAB is closed", "le VAB est fermé");
            t("main {0} part(s), workspace {1} part(s) in {2} assembly(ies)", "principale : {0} pièce(s), espace : {1} pièce(s) en {2} assemblage(s)");
            t("unknown (the VAB state could not be read)", "inconnu (état du VAB illisible)");
            t("no main rocket to restore by method B", "aucune fusée principale à restaurer par la méthode B");
            t("method A: {0}; method B: {1}", "méthode A : {0} ; méthode B : {1}");

            // Import checks
            t("Not valid JSON: {0}", "JSON non valide : {0}");
            t("Not a JSON object.", "Ce n'est pas un objet JSON.");
            t("game_assembly is not valid JSON: {0}", "game_assembly n'est pas un JSON valide : {0}");
            t("This export has no game_assembly with a \"parts\" list.", "Cet export n'a pas de game_assembly avec une liste « parts ».");
            t("This is a parts dump, not a rocket: import an export or a game assembly.", "C'est une liste de pièces, pas une fusée : importez un export ou un assemblage.");
            t("Workspace entry #{0} has no Assembly with a \"parts\" list.", "L'entrée n° {0} de l'espace de travail n'a pas d'assemblage avec « parts ».");
            t("This workspace file has no assembly.", "Ce fichier d'espace de travail n'a aucun assemblage.");
            t("Unrecognized JSON: expected a {0} export, a game assembly (with \"parts\") or a VAB workspace file (with \"Assemblies\").",
              "JSON non reconnu : attendu un export {0}, un assemblage (avec « parts ») ou un espace de travail du VAB (avec « Assemblies »).");
            t("The assembly has no \"parts\" list.", "L'assemblage n'a pas de liste « parts ».");
            t("The assembly has no part.", "L'assemblage n'a aucune pièce.");
            t("Part #{0} is not a JSON object.", "La pièce n° {0} n'est pas un objet JSON.");
            t("Part #{0} has no partName.", "La pièce n° {0} n'a pas de partName.");
            t("Part #{0} ({1}) has no valid PartGuid.", "La pièce n° {0} ({1}) n'a pas de PartGuid valide.");
            t("PartGuid {0} is used by more than one part.", "Le PartGuid {0} sert à plusieurs pièces.");
            t("AssemblyOABConfig.RootGuid ({0}) is not one of the parts.", "AssemblyOABConfig.RootGuid ({0}) n'est aucune des pièces.");
            t("Part #{0} ({1}) node \"{2}\" points to part {3}, which is not in the assembly.",
              "La pièce n° {0} ({1}), nœud « {2} », pointe vers la pièce {3}, absente de l'assemblage.");
            t("... and {0} more problem(s).", "... et {0} autre(s) problème(s).");
            t("Refused: {0} part(s) not available in this VAB: {1}. Your rocket was not changed.",
              "Refusé : {0} pièce(s) indisponible(s) dans ce VAB : {1}. Votre fusée n'a pas été modifiée.");
            t("{0} (not unlocked)", "{0} (non débloquée)");
            t("{0} (unknown part)", "{0} (pièce inconnue)");
            t("{0}: capacity {1} -> {2} (part definition)", "{0} : capacité {1} -> {2} (définition de la pièce)");
            t("{0}: amount {1} -> {2} (capacity)", "{0} : quantité {1} -> {2} (capacité)");
            t("{0}: amount {1} -> 0", "{0} : quantité {1} -> 0");
            t("No text.", "Aucun texte.");
            t("Unexpected content after the JSON value (line {0}).", "Contenu inattendu après la valeur JSON (ligne {0}).");
        }
    }
}
