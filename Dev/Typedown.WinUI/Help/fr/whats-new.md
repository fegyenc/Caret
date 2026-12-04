# Nouveautés de Caret

Les principaux changements, du plus récent au plus ancien. Chaque fonction a sa propre rubrique dans ce menu ; cette page vous dit seulement où regarder.

## Version 2.14 : les PDF scientifiques se lisent mieux

- Convertir un article scientifique, ou un autre PDF avec des formules et des graphiques, donne un Markdown plus propre, par des règles sur ce PC : les indices et les exposants restent dans leur phrase (`T_LLM`, `K^xy`) ; une formule centrée tient sur une ligne (`∑_{i=1}^{n}`, une fraction en `1/N`) ; un graphique ou un schéma dessiné dans le PDF devient un seul repère avec sa légende, `[Figure 2: ...]`, au lieu de ses étiquettes isolées et des valeurs de ses axes. Voir *Convertir des documents et des e-mails*.
- Les notes de bas de page ne tombent plus au milieu d’une phrase, l’en-tête courant de chaque page est omis, chaque entrée sous Références est un élément de liste, les titres de tableau au-dessus d’un groupe de colonnes sont écrits au-dessus de chaque colonne et les auteurs de la première page sont un élément de liste chacun.
- Les exports Word et .zip et la collecte des images d’une note ne lisent plus une image sur un autre ordinateur (un chemin réseau que la note nomme), ce qui faisait envoyer à Windows votre identification à cet ordinateur. Une image sur un lecteur réseau connecté est toujours lue.

## Version 2.13 : plus sûr avec les notes et les fichiers des autres

- Les **images d’Internet** d’une note attendent votre décision : une barre au-dessus de la note propose **Charger les images** (cette note) ou **Toujours charger**, car les charger indique à leur site que la note a été ouverte. *Paramètres* > **Images d’Internet** : Demander (par défaut), Toujours charger ou Ne jamais charger. Voir *Premiers pas avec Caret*.
- Une note ou un fichier XML ne peut plus faire se connecter Windows à un autre ordinateur (une image, un lien ou un schéma sur un partage réseau qu’il nomme), et l’éditeur reste sur la page de Caret : un bouton dans le HTML d’une note ne peut plus l’envoyer vers un site web.
- Un lien dans une note n’ouvre plus les anciens formats Office .doc, .xls et .ppt, qui peuvent contenir des macros : le fichier est montré dans l’Explorateur de fichiers.
- Corrigé : une note avec une image dans son HTML pouvait s’ouvrir vide. Une image de votre PC dans le HTML d’une note s’affiche maintenant.
- **Ajouter un commentaire** quand les marques de révision sont masquées propose de les afficher, puis attend que l’éditeur les dessine (deux secondes au plus) au lieu d’une courte pause fixe : un PC lent ne perd plus votre sélection.

## Version 2.12 : factures reçues par e-mail, liste de l’administration fiscale, sceaux des CFDI

- *Factures dans un seul tableau* lit aussi les archives ZIP et les e-mails enregistrés (.eml, .msg) du dossier, et ce qu’ils contiennent (un ZIP joint à un e-mail, un e-mail transféré) : chaque facture est une ligne, la colonne File dit d’où elle vient (`mail.eml › facture.xml`) et la même pièce jointe répétée dans une conversation est comptée une fois. Rien n’est décompressé sur le disque.
- **Comparer avec la liste de l’administration fiscale...** (sur la même carte) compare le dossier avec la liste de la période : les métadonnées du SAT, la liste du portail de la DIAN, le Registro de Compras y Ventas du SII ou toute liste avec une colonne de codes uniques. Le tableau dit quelles factures de la liste n’ont pas de XML, lesquelles la liste dit annulées ou rejetées (hors totaux) et quels fichiers XML ne sont pas dans la liste ; le classeur reçoit une feuille avec tous les constats. Seules la période et l’entreprise de la liste sont comparées.
- Mexique : une facture PPD (payée plus tard) dit ce qu’ont payé ses compléments de paiement du dossier : rien, une partie avec le solde, ou tout.
- Mexique : la bande sous le code d’un CFDI 4.0 ou 3.3 vérifie son sceau avec les règles du SAT pour la cadena original : « Sceau valide » avec qui l’a scellé, ou « Modifié après le scellement ». Un CFDI scellé demande confirmation avant d’être enregistré. *Factures dans un seul tableau* a une colonne Signature.
- Un enregistrement qui ne peut pas être écrit le dit maintenant, avec la raison donnée par Windows, et la note reste ouverte. Quand l’accès contrôlé aux dossiers de la Sécurité Windows protège le dossier, le message dit où autoriser Caret.

## Version 2.11 : signatures, tableaux vers Excel, encadrés

- La bande sous le code d’une facture électronique vérifie sa signature numérique, sur votre PC : valide, avec le signataire, ou modifiée après la signature ; pour un document brésilien, elle dit aussi si le signataire est l’entreprise émettrice. Le nom et l’identifiant sont ce que dit le certificat : ni sa révocation ni l’autorité qui l’a délivré ne sont vérifiées. Voir *Convertir en Markdown*.
- La réforme fiscale du Brésil (IBS, CBS et la taxe sélective) dans la version lisible de la NF-e, de la NFS-e et du CT-e, et la nouvelle NFS-e nationale ; le documento soporte, les documentos equivalentes et les événements de l’acheteur en Colombie.
- **Fichier** > **Exporter** > **Tableaux (Excel, CSV)** enregistre les tableaux d’une note : un classeur Excel avec une feuille par tableau et les nombres comme nombres, ou le tableau du curseur en CSV.
- **Paragraphe** > **Encadré** transforme un paragraphe en cadre coloré (une note, une astuce, un point important, un avertissement ou une mise en garde), dans l’éditeur, l’aperçu et toutes les exportations, Word compris.
- **Édition** > **Copier comme figure en texte** copie le tableau sous le curseur dessiné avec des traits, ou ses nombres en graphique à barres, en texte brut pour un e-mail ou un chat.
- Le premier démarrage ouvre l’**Accueil**, avec une carte pour les factures électroniques. Si l’éditeur ne peut pas démarrer (WebView2 absent du PC), Caret le dit et propose le téléchargement de Microsoft.

## Version 2.10 : numérisations, captures d’écran et une barre latérale plus claire

- **Édition** > **Coller le texte d’une image (OCR)** lit une capture d’écran ou une image du presse-papiers (Win+Maj+S en fait une) avec l’OCR de Windows, sur votre PC, et colle son texte à l’emplacement du curseur. Sans document à l’écran, le texte s’ouvre dans une nouvelle note ; si vous changez de document pendant la lecture de l’image, le texte est copié dans le presse-papiers.
- Sur la page **Documents et numérisations**, activez **Lire aussi les images des dossiers (OCR)** et un dossier que vous choisissez ou déposez donne à l’OCR ses images (PNG, JPG, BMP, TIFF) en plus de ses documents. C’est désactivé au départ, et un dossier de 30 images ou plus demande avant de commencer. Les options d’OCR passent en premier sur la page, et la ligne sous la zone de dépôt nomme les numérisations et les images.
- La barre latérale est en trois groupes : **Convertir** (**Documents et numérisations**, qui s’appelait *Convertir en Markdown*, **E-mails Outlook** et **Factures dans un seul tableau**), **Ce document** (**Révision**, **Marques de discours** et, pour un fichier XML, **Outils XML**) et **Bibliothèque**. **Masquer les données personnelles...** est aussi dans le panneau **Révision**, et la carte du bas affiche une astuce.

## Version 2.9 : Brésil et Portugal, outils XML, numérisations

- Plus de documents électroniques en langage clair : la NFS-e nationale du Brésil (facture de services), le CT-e (document de transport) et le MDF-e (manifeste), avec leurs événements, et le fichier d'audit SAF-T (PT) du Portugal, avec des vérifications des totaux et des taxes. Un dossier de factures (*Factures dans un seul tableau*) peut les mélanger : un CT-e remplacé par un CT-e de substitution est listé, mais pas ajouté aux totaux. Voir la rubrique *Convertir en Markdown*.
- Fichiers XML : la structure dans la liste *Plan* et sur la carte du document ; un morceau de XML avec plusieurs éléments côte à côte est lu et mis en forme comme un fragment ; **Édition** > **Coller comme XML** met le presse-papiers dans la note comme bloc de code et l'ouvre comme document XML ; un clic sur une valeur de la version lisible la sélectionne dans le code.
- **Édition** > **Masquer les données personnelles...** masque les adresses e-mail, numéros de téléphone, IBAN, numéros de carte, numéros d'identité et les noms que vous listez, dans toute note ou tout fichier XML : dans une copie ou dans la note elle-même (un Annuler la rend).
- PDF : ne convertissez que certaines pages (la zone *Pages du PDF* de la page Convertir) ; lisez numérisations et photos de pages avec l'OCR de Windows, sur votre PC ; et ajoutez filigrane, en-tête, pied de page et numéros de page à l'export (**Fichier** > **Exporter** > **PDF...**).

## Version 2.7 : les fichiers XML, en langage clair

- Lisez un fichier XML comme un document. Ouvrez-le, déposez-le sur la fenêtre ou choisissez-le sur la page Convertir. Caret connaît les factures électroniques de Colombie (DIAN), du Mexique (CFDI), du Brésil (NF-e et NFC-e), du Pérou (SUNAT) et du Chili (DTE) et d'autres factures UBL, et explique leurs codes en mots (en anglais, espagnol ou portugais). Tout autre XML devient un plan. Voir la rubrique *Convertir en Markdown*.
- Un dossier de factures en un seul tableau (page Convertir, *Factures dans un seul tableau*) : Excel, CSV ou Markdown, avec les avoirs soustraits et les doublons comptés une fois.
- Modifiez les fichiers XML. Ils s'ouvrent comme du code, avec la version lisible à côté. Une bande dit en langage clair si le XML est bien formé et où il ne l'est pas ; **Édition** > **Mettre en forme le XML** range seulement les espaces blancs ; **Édition** > **Vérifier avec un schéma...** compare le fichier à un XSD. Le fichier est enregistré comme il était écrit. Voir *Modifier des fichiers XML* dans la même rubrique.
- **Accéder au fichier** (`Ctrl+K`) liste les fichiers XML, et Windows propose Caret dans *Ouvrir avec* pour les fichiers .xml, .xsd, .xsl et .xslt.
- Les images voyagent avec la note : **Fichier** > **Exporter** > **Markdown avec images (.zip)...**, rassemblez les images à côté de la note, et **Paragraphe** > **Graphique à partir du tableau...**

## Version 2.6 : la fenêtre vient à vous

- **Palette de commandes** (`Ctrl+Maj+P`, **Affichage** > **Palette de commandes**) : tapez quelques lettres de ce que vous voulez faire, une commande, un réglage ou une note, puis appuyez sur Entrée.
- **Panneau Inspecteur** (`Ctrl+Maj+I`, **Affichage** > **Panneau Inspecteur**) : une colonne à côté de la note avec son plan, ses marques de révision, le chronométrage du discours, toutes les occurrences de la recherche et l'**Historique** de la note, les versions enregistrées précédentes que vous pouvez comparer et restaurer. Les copies des notes enregistrées restent sur votre PC.
- **Carte du document** (**Affichage** > **Carte du document**) : une bande fine au bord droit qui montre où vous êtes dans la note et où sont les titres, les commentaires et les modifications.
- Une barre d'état qui dit l'essentiel : quand le fichier a été enregistré, les mots et le temps de lecture, la sélection, les marques de révision. Un segment sans rien à dire n'est pas affiché.
- Une petite barre d'outils au-dessus des mots sélectionnés, avec les mises en forme courantes et un bouton qui fait **Copier comme texte WhatsApp**.
- Déposez des fichiers n'importe où dans la fenêtre (Word, PDF, Excel, PowerPoint, CSV, e-mails ou un dossier) pour les convertir en Markdown. Un plateau montre les tâches, avec Ouvrir, Afficher dans le dossier, Comparer et Réessayer.
- Cartes d'apparence (**Paramètres** > **Apparence**) : voyez le jeu de couleurs dans un aperçu en direct, retrouvez ce que vous avez changé et revenez au jeu de couleurs en un clic.
- Le clavier d'abord : appuyez sur `Alt` pour voir quelle touche atteint chaque bouton, et sur `Ctrl+Maj+/` pour la liste de tous les raccourcis (**Raccourcis clavier** dans le menu Aide).
- Accueil comme page de travail : les fichiers sur lesquels vous travailliez, ce que vous pouvez commencer et vos dossiers, en trois colonnes.
- Corrections : les couleurs de toute la fenêtre suivent tout de suite un changement de thème, et les repères de touches disparaissent quand la fenêtre défile.

## Version 2.5 : envoyez-le en fichier Word

**Fichier** > **Exporter** > **Document Word (.docx)** écrit un vrai fichier Word sur votre PC, avec titres, listes, tableaux, images, notes de bas de page, table des matières, modifications suivies et commentaires. Word n'a pas besoin d'être installé. Voir la rubrique *Exporter vers Word*.

## Version 2.0 : écrivez-le, suivez-le, dites-le

- Suivi des modifications pendant que vous éditez (**Révision**), commentaires, accepter ou rejeter, et comparer un fichier avec une version antérieure.
- **Marques de discours** et **téléprompteur** pour vos discours, avec horloge et répétition.
- Correcteur orthographique, **Copier comme texte WhatsApp**, un menu Aide, et le portugais du Brésil, le polonais et l'espagnol de tous les pays hispanophones.

## Version 1.6 : des fichiers depuis l'Explorateur

Clic droit Convertir en Markdown dans l'Explorateur de fichiers, un onglet peut être déposé sur une autre fenêtre de Caret, un menu contextuel dans l'éditeur et une bien meilleure conversion de vrais fichiers PDF, Word, Excel, PowerPoint et e-mail.

## Version 1.5

Un onglet peut être glissé dans sa propre fenêtre, et la barre latérale défile et se replie. Le masquage des données personnelles dans les e-mails trouve aussi les noms dans les formules d'appel et de politesse.

## Version 1.4 : onglets et nouvelle apparence

Plusieurs documents dans une fenêtre, une page Paramètres, des jeux de couleurs, des dispositions et un meilleur contraste.

## Version 1.3 : e-mails Outlook

Les **E-mails Outlook** deviennent du Markdown propre, un fichier pour toute une conversation, avec les données personnelles masquées si vous le voulez.

## Version 1.2 : Convertir en Markdown

**Convertir en Markdown** lit les fichiers Word, PDF, Excel et PowerPoint, le français et l'espagnol ont été ajoutés, et les lettres accentuées sont correctes dans les fichiers qui ne sont pas en UTF-8.

## Version 1.0

L'éditeur lui-même : un éditeur Markdown qui montre le texte tel qu'il sera, avec tableaux, liens et images, favoris et fichiers récents, et rien n'est envoyé nulle part.
