# Premiers pas avec Caret

Caret est un éditeur Markdown tranquille pour Windows. Il transforme aussi vos fichiers Word, Excel, PowerPoint, PDF et vos e-mails Outlook en Markdown propre. Tout se passe sur votre PC : pas de compte, pas de cloud, pas d'IA.

## Écrire

- **Nouvelle note** (en haut de la barre latérale) crée une note. Les boutons **Visuel**, **Code** et **Fractionné** (en haut à droite) permettent de passer d'une page mise en forme au Markdown brut, ou aux deux côte à côte.
- Plusieurs documents s'ouvrent dans des *onglets*. `Ctrl+W` en ferme un, `Ctrl+Tab` passe de l'un à l'autre et `Ctrl+K` va directement à n'importe quel fichier de votre dossier.
- **Paragraphe > Encadré** transforme le paragraphe du curseur en un encadré de couleur : une remarque, une astuce, un point important, un avertissement ou une mise en garde (aussi dans le menu du clic droit). Il s'écrit comme sur GitHub (`> [!NOTE]` à la première ligne d'une citation), le fichier reste donc du Markdown simple ; l'encadré est conservé dans l'aperçu et en PDF, HTML et Word.
- **Bibliothèque > Modèles** garde vos modèles. **Ajouter les modèles de départ** apporte un ensemble de modèles dans la langue de l'interface : lettres, CV, rapport, compte rendu, discours et présentation.
- L'orthographe est vérifiée avec le correcteur de Windows, hors connexion. Faites un clic droit sur un mot souligné pour obtenir des suggestions.
- Votre travail est enregistré au fur et à mesure (Paramètres > Général > Enregistrement automatique) et récupéré après un plantage.
- Les **images d’Internet** d’une note ne sont chargées que si vous le décidez : une barre au-dessus de la note propose **Charger les images** (pour cette note) ou **Toujours charger**. Charger une image indique à son site que la note a été ouverte, et d’où ; tant qu’elles ne sont pas chargées, une note qu’on vous envoie ne peut pas signaler quand vous la lisez. *Paramètres* > **Images d’Internet** : Demander (par défaut), Toujours charger ou Ne jamais charger. Les images de votre PC s’affichent toujours.
- Où est le fichier ? Faites un clic droit sur un fichier dans **Récents**, dans **Favoris** ou sur la page de démarrage, ou utilisez le menu **Fichier** pour le fichier ouvert : **Afficher dans l'Explorateur de fichiers** ouvre son dossier avec le fichier sélectionné, et **Copier en tant que chemin d'accès** et **Copier le lien du fichier** copient son emplacement.

## Convertir

**Documents et numérisations** (barre latérale) transforme les fichiers Word, Excel, PowerPoint, PDF et CSV en Markdown, et **E-mails Outlook** transforme toute une conversation d'e-mails en un seul fichier propre. Voir la rubrique *Convertir des documents et des e-mails*.

## Réviser et parler

- **Révision** ajoute des commentaires, compare deux versions d'un fichier et vous laisse accepter ou rejeter chaque modification. Voir *Révision : commentaires et modifications*.
- Les **Marques de discours** vous aident à préparer une intervention : pauses, rythme, accentuation, durée, téléprompteur. Voir *Marques de discours*.

## Partager

**Fichier** > **Exporter** écrit du HTML, du PDF, du texte brut et un vrai **Document Word (.docx)** avec titres, listes, tableaux, images, notes de bas de page, équations, et les commentaires et modifications suivies d’une révision. Voir *Exporter vers Word*. **Markdown avec images (.zip)** met la note et ses images dans un seul zip, avec les liens des images rendus relatifs dans la copie, pour que vous puissiez l’envoyer à quelqu’un et que les images suivent (Windows ouvre un zip sans programme supplémentaire). Les images du web (liens http) ne sont pas copiées : la personne qui reçoit le zip doit être en ligne pour les voir. La note et son fichier ne changent pas. **Tableaux (Excel, CSV)** enregistre les tableaux de la note : un classeur Excel reçoit tous les tableaux, une feuille chacun nommée d’après le titre au-dessus, avec les nombres comme nombres (1 234,50 ou 12 %) et les codes comme texte (un SIRET, 007) ; un fichier CSV reçoit le tableau du curseur. **Rassembler les images à côté de cette note** (menu Fichier) va un pas plus loin pour une note que vous gardez : elle copie les images vers lesquelles la note pointe depuis d’autres endroits dans un dossier images à côté d’elle et rend les liens relatifs (Ctrl+Z remet les anciens liens, mais les fichiers copiés restent dans le dossier images), de sorte qu’une copie du dossier de la note soit complète. Les nouvelles installations collent déjà les images à côté de la note ; voir *Paramètres*.

Dans les options du PDF, vous pouvez ajouter un filigrane (BROUILLON, CONFIDENTIEL ou le texte que vous tapez), un texte d'en-tête, un texte de pied de page et des numéros de page (1 / 3). Ils sont imprimés sur chaque page et ajoutés seulement pour l'export : la note ne change pas. Un en-tête, un pied de page ou des numéros de page à vous remplacent l'en-tête et le pied de page du navigateur (date, titre et adresse).

**Édition** > **Copier comme figure en texte** met dans le presse-papiers le tableau du curseur dessiné avec des traits (**Tableau**), ou ses nombres, ou ceux d'une liste comme « Pommes : 12 », sous forme de barres dessinées avec des blocs (**Graphique à barres**). C'est pour un e-mail, une discussion ou un ticket, où un tableau Markdown ou une image ne passe pas ; il s'aligne dans une police à chasse fixe ainsi que dans Outlook et Word. La note ne change pas.

## Où trouver quoi

- **Paramètres** (la roue dentée en haut à droite, ou `Ctrl+,`) : langue, couleurs, mise en page, orthographe, révision, etc. La zone de recherche retrouve un paramètre par son nom.
- **Aide** (ce menu) contient ces rubriques, un lien pour signaler un problème et la page À propos.
- Caret conserve ses propres paramètres et les copies de votre travail non enregistré dans son propre dossier. Il ne déplace ni ne modifie jamais vos documents tant que vous ne les enregistrez pas.

## Un problème, ou il manque quelque chose ?

Choisissez **Aide > Signaler un problème...**. Cela ouvre la page du projet sur GitHub, où vous pouvez décrire ce qui s'est passé ou demander une nouveauté. Caret n'envoie jamais rien de lui-même.