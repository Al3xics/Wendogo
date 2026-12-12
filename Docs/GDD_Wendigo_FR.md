# Wendigo — Game Design Document (original French, text only)

Text of `Docs/GDD_Wendigo.pdf` page by page, for searching and quick reading. The PDF (pictures, layout) is the reference;
the French original `Docs/GDD_Wendigo.pdf` is the source of truth for the rules.
Regenerate: `python Tools/Agent/gdd/to_text.py Docs/GDD_Wendigo.pdf Docs/GDD_Wendigo_FR.md "Wendigo — Game Design Document (original French, text only)"`.

## Page 1

Game Design Document
KMEID RALPH, BRAULT GABRIEL, FINDJI ARTHUR, NGANN YONN JOSUE ALEXANDRE, HASSANI AMINE, MALABAT LUCIE, ALLEMANDOU SAMRA, LUZOLO VALENTIN, MARTINHO ALEXIS, REVOL BUISSON Martin

## Page 2

GAME PITCH
Pitch :
Dans Wendigo, vous incarnez des survivants et un Wendigo dissimulé parmi eux. Chacun connaît son rôle, mais l'identité des autres reste secrète. Le jour, les joueurs coopèrent pour survivre, récolter des ressources et se préparer au pire. Mais à la nuit tombée, les masques peuvent tomber… et le monstre peut frapper.
Pour l’emporter, les survivants doivent réussir le rituel qui bannira la créature avant 12 tours (donc 6 jours 6 nuits) ou tuer le Wendigo. La bête gagne en éliminant tous les survivants ou en survivant les 12 tours sans que le rituel ne soit complété.
Caractéristiques :
Genre : Jeu de cartes mobile.
Public cible : Fan de jeux de plateau/fan de jeu de bluff.
Plateformes : Android.
Moteur de développement : Unity 6.

## Page 3

3C : CHARACTER
Description : Le joueur incarne un survivant ou le Wendigo dans une partie à 4 joueurs (3 survivants et un Wendigo). Chaque joueur dispose : de 2 points d'action par tour, de 8 PV au départ, et d’une main de 5 cartes. Un joueur qui joue une carte pioche automatiquement de sorte à avoir toujours 5 cartes en main. La pioche se fait au choix entre 2 decks.
Déplacements : Les personnages n’ont pas d’incarnation physique dans un espace navigable, mais sont représentés via un portrait, une barre de PV, et un emplacement pour jouer les cartes. Le gameplay repose exclusivement sur la sélection d’actions contextuelles à l’aide d’une interface tactile.
Mécaniques : Le joueur dispose d'une barre de vie et de points d’action (PA). Chaque carte jouée coûte 1 PA et a un effet immédiat. Les decks dans lesquels le joueur peut piocher sont : ressources (bois/nourriture) ou actions (attaque, défense, sabotage). Le jeu se déroule en alternant un tour jour et un tour nuit, un tour est complété lorsque chaque joueur en vie a fini de jouer. La nuit, un joueur ne peut pas voir les actions réalisées par les autres.
Wendigo 3

## Page 4

Magic Bullets 3C : CHARACTER
Metric Specs A
Points de Vie 8
Cartes en main max 5
Pioche / cycle 4 cartes (deck ressource ou action).
Points d’Action (PA) 4 PA par cycle jour/nuit.
Durée d’un tour 45 (tour) ~1 min (vote).
Carte jouée Action ou défense, certaines faces
cachées.
Les rôles seront affichés sur l’écran des joueurs, précisant
Affichage du rôle
l’identité de chacun. Wendigo

## Page 5

Magic Bullets 3C : CONTROLLER
Description : Le jeu est conçu pour un support mobile et repose entièrement sur une interface tactile. Toutes les interactions se font via des appuis courts, des glissements ou des appuis longs pour afficher plus d’informations.
Contrôles : Le joueur sélectionne ses cartes par tap pour les lire ou les jouer, peut glisser une carte vers une cible (joueur, rituel, etc.), ou effectuer un tap long pour agrandir une carte et lire son effet complet. Aucune mécanique de déplacement libre n’est utilisée, les actions sont guidées par des choix contextuels à l’écran.
Wendigo 5

## Page 6

3C : CAMÉRA
Magic Bullets
Perspective : Vue 2D fixe frontale centrée sur un feu de camp. Les personnages sont alignés autour, visibles avec leurs PV, PA et noms. La scène est statique, mais animée (jour/nuit, flammes, lune…).
UI : Trois zones : Haut : avatars des autres joueurs et rituel. Centre : avatar incarné par l'utilisateur (nom, avatar, PV, ressources, timer). Bas : main du joueur (max 5 cartes), triée par code couleur, avec zones de dépôt.
Signes et Feedbacks: https://docs.google.com/spreadsheets/d/1iTrEOvK0ELKJsuV0cNt_SgK9lg_blXdrB3LFn6El
-eg/edit?gid=0#gid=0
Wendigo 6 Camera in game

## Page 7

Mécaniques

## Page 8

Rôles et conditions de victoire
2 Rôles : Chaque joueur reçoit un rôle attribué aléatoirement : 1 Wendigo et 3 Survivants.
Wendigo :
Survivants :
• Tuer les survivants en baissant leurs pts de vie à 0.
• Réduire les pts de vie du Wendigo à 0.
• Survivre 12 tours.
• Compléter le rituel avant 12 tours.

## Page 9

RITUEL
Pour gagner :
Les survivants doivent accomplir le rituel en dépensant X ressources de chaque type à l’aide de la carte rituel.
Lorsque le nombre requis de ressources est atteint, le Wendigo est vaincu et les survivants remportent la partie.
Ressources nécessaires :
- 6 unités de nourriture.
- 6 unités de bois .

## Page 10

GESTION DE LA FAIM
Faim:
• Les joueurs sont soumis à la faim.
• À chaque début de journée, s’ils n’ont pas dans leur stock 1 nourriture, ils perdent 1 PV.
• Dans le cas où ils possèdent une nourriture c’est la nourriture qui est détruite mais ils ne perdent pas de PV.
• Cette ressource à donc un double intérêt : Construire le rituel et se nourrir.

## Page 11

CYCLE JOUR NUIT
Jour/Nuit :
Le jeu alterne entre 2 phases : le Jour et la Nuit.
• Le jeu commence par la phase de Jour.
• Les actions de la nuit précédente sont révélées le jour.
• Une fois que tous les joueurs ont joué, ils passent à la
phase suivante (nuit ou jour selon l’alternance).
• Chaque joueur a 45 secondes pour jouer son tour.

## Page 12

CYCLE JOUR NUIT
Pendant la phase de nuit, les joueurs agissent à tour de rôle, mais leurs actions restent cachées. Ce n’est que le lendemain, à l’aube, que les conséquences de ces actions deviennent visibles : gain ou perte de ressources, dégâts infligés, progression du rituel, votes, etc. Ce système introduit une part d’incertitude tactique, renforçant la tension et le doute entre les participants.
Au début de chaque phase de jour, chaque joueur doit obligatoirement consommer 1 unité de nourriture. En cas de pénurie, il perd automatiquement 1 point de vie, ce qui renforce la pression sur la gestion individuelle des ressources.
Les actions spéciales du Wendigo :
Chaque nuit, le Wendigo reçoit deux actions uniques représenter par un bouton qui lui sont exclusivement réservées :
Attaque : une action nocturne furtive qui inflige des dégâts à un joueur ciblé.
Leurre : une action permanente disponible dès qu’il possède exactement deux ressources (bois ou nourriture), permettant d’injecter une ou deux fausses ressources dans le rituel. Cet effet est invisible à l’instant T et ne se révèle qu’au moment où les survivants pensent avoir complété le rituel, semant ainsi confusion et désorganisation.
Ces actions, accessibles pour 1 PA chacune, permettent au Wendigo de profiter de la phase de nuit pour saboter ou éliminer sans être immédiatement repéré. Les actions nocturnes sont une opportunité stratégique cruciale pour le joueur imposteur.

## Page 13

CHAT VOCAL
Chat vocale pendant la partie : Le chat vocal permet aux joueurs de échanger
librement des conseils, de négocier une stratégie commune, et de
coordonner leurs actions en temps réel. Par exemple, ils peuvent décider
ensemble s’il vaut mieux se concentrer sur la construction du rituel ou partir à
la traque du Wendigo selon l’évolution de la partie.

## Page 14

POINTS D'ACTION ET PIOCHE
Les deux decks dans lesquels le joueur
peut choisir de piocher ses cartes.
Déroulement d’un tour de jeu : Au début de son tour, de jour comme de nuit, chaque joueur dispose de 2 Points d’Action (PA) à utiliser.
1 PA permet de jouer une carte depuis sa main. Toutes les cartes coûtent 1 PA.
Le joueur peut également défausser jusqu’à 2 cartes maximum dans le but d’en piocher de nouvelles, et ce sans consommer de PA.
Si le temps imparti s’achève sans que le joueur ait utilisé ses PA, son tour est automatiquement passé.
1 2
À la fin de son tour, le joueur doit toujours avoir 5 cartes en main. Ainsi, après avoir joué ou défaussé, il pioche immédiatement pour compléter sa main. Il choisit librement de piocher ses cartes dans le deck Ressource ou le deck Action, selon sa stratégie.
1 = Deck de ressource. 2 = Deck d’action.

## Page 15

TYPES DE CARTES
Les cartes action immédiates Les cartes ressources
Les cartes face cachées
Elles sont posées face cachée devant chaque joueur tant que leurs conditions
instantanément. Permettant de recevoir X
Leurs effets s'activent
ressources.
d'activation ne sont pas remplies.

## Page 16

DEROULEMENT D'UNE PARTIE
Tour 1 – Phase de Jour
Pas de faim jour 1, le système se déclenche le jour suivant pour que les joueurs puissent récolter de la nourriture.
1) Tous les joueurs piochent 5 cartes, 3 cartes actions et 2 cartes ressources.

## Page 17

DEROULEMENT D'UNE PARTIE
Tour 1 – Phase de Jour
Ce premier tour a pour principal objectif de préparer le terrain pour les manches
suivantes.
Les joueurs disposent de plusieurs possibilités :
- Collecter des ressources pour renforcer leur position.
- Entamer le rituel, s'ils possèdent les cartes requises.
- Poser des pièges afin de se protéger contre les attaques du Wendigo.
- Déclencher un vote, bien que cette option soit particulièrement risquée à ce
stade, en l’absence d’informations concrètes.
Par exemple : le joueur 1, ayant mis une carte face
caché il ne se prendra pas de dégâts.

## Page 18

DEROULEMENT D'UNE PARTIE
Tour 2 – Phase de Nuit
Le Wendigo peut agir avec une grande discrétion pour brouiller les pistes, par exemple s’attaquer lui-même, dans le but de détourner les
soupçons et se faire passer pour une victime lors de la phase suivante.
S’il choisit d’attaquer un autre joueur, il peut éviter de cibler celui qui a posé une carte face cachée, de peur que l’attaque ne soit inefficace
ou révélatrice. Concernant la pose de fausses ressources dans le rituel, bien que cette manœuvre soit risquée, elle est plus subtile si elle est
effectuée en plein jour, lorsque tous les joueurs sont témoins. Ce choix tactique peut semer le doute sans éveiller de soupçons immédiats.
Pendant ce temps, les autres joueurs continuent à récolter des ressources, placer des pièges, ou contribuer au rituel, tout en surveillant les
comportements suspects.
Grâce à l’action Coup d’Œil, il est possible de consulter la main d’un autre joueur, ce qui peut s’avérer décisif pour identifier des incohérences
ou démasquer le Wendigo.

## Page 19

Intérêts stratégiques des cartes
Certaines cartes révèlent toute leur pertinence dans des contextes précis. Il est
donc crucial de bien les illustrer et d’en expliquer les usages, car ce sont elles qui
enrichissent la profondeur stratégique du jeu.
Leur efficacité dépend naturellement du rôle incarné par le joueur. Toutefois,
chaque carte a été conçue pour conserver une utilité quelle que soit les rôles
Survivant ou Wendigo afin d’offrir des possibilités tactiques équilibrées et
intéressantes des deux côtés.

## Page 20

SITUATION INTERRESSANTE : CARTE DIVINATION
Condition de déclenchement :
- Avoir au minimum un Point d'action.
- Les effets de la carte ne sont visibles que le jour.
- Tous les joueurs, sauf la personne qui joue la carte
divination, dévoilent deux cartes au hasard.
- La carte à des avantages stratégiques pour le Wendigo et
pour les Survivants.

## Page 21

POUR LE WENDIGO
Avantage pour le Wendigo :
La carte Divination offre au Wendigo la possibilité de consulter la main des autres joueurs,
lui permettant ainsi d’affiner sa stratégie.
Par exemple, si le Wendigo constate que le joueur 2 est affaibli, il peut envisager de l’éliminer
au cours de la prochaine nuit. En jouant la carte Divination, il découvre que ce joueur détient
un piège, ce qui modifie considérablement les plans initiaux.
Plus tard, lorsqu’une carte face cachée est posée sur le plateau du joueur 2, il est légitime de
penser qu’il s’agit du piège identifié précédemment. Cette information pousse le Wendigo à
ajuster sa stratégie, évitant ainsi une attaque risquée.

## Page 22

POUR LE WENDIGO
Risques pour le Wendigo : les limites stratégiques de la carte Divination ne révèle que deux cartes choisies aléatoirement dans la main d’un joueur. Cette restriction expose le Wendigo à une lecture partielle, voire trompeuse, des intentions adverses.
Reprenons l’exemple précédent : le Wendigo identifie qu’un joueur détient un piège, sans savoir qu’une carte ressource est également présente dans sa main. Lors du tour suivant, c’est la ressource et non le piège qui est jouée.
Pensant que le piège serait activé, le Wendigo suspend son attaque, par prudence. Une décision qui se solde par la perte d’une occasion cruciale d’éliminer un adversaire.
Ironiquement, l’usage de Divination a généré une hésitation stratégique qui n’aurait peut- être pas existé sans cette information incomplète.

## Page 23

POUR LE SURVIVANT
Avantages de la carte Divination pour le Survivant : La carte Divination offre au Survivant un potentiel stratégique précieux. Elle peut servir à innocenter un joueur ou à recueillir des indices sérieux sur l’identité du Wendigo, selon le contexte.
Par exemple : Le rituel stagne depuis plusieurs tours. Des échanges s’amorcent entre les joueurs : • « Je ne tombe jamais sur la carte de construction du rituel. » • « Je n’ai pas les ressources nécessaires. »
Pour démêler le vrai du faux, le joueur joue Divination afin de vérifier la sincérité de leurs affirmations.
Résultat : le joueur 3, qui prétendait ne pas pouvoir construire, possède bel et bien la carte nécessaire. Un autre joueur détient quant à lui deux cartes sans lien avec le rituel ce qui ne l’innocente pas totalement, mais nourrit les soupçons à son encontre.

## Page 24

POUR LE SURVIVANT
Risques de fausse piste avec la carte Divination : Chez les Survivants, l’utilisation de la carte Divination peut parfois entraîner des interprétations erronées. Se fier uniquement à ce qu’elle révèle expose à des jugements hâtifs.
Prenons le cas d’un joueur qui aurait simplement pris une mauvaise décision stratégique ou agie selon une logique personnelle mal comprise. Si ses actions ne semblent pas contribuer clairement à la victoire des Survivants, les soupçons risquent de se focaliser injustement sur lui. Les échanges s’enveniment : « Pourquoi n’as-tu pas construit alors que tu avais la carte en main ? »
Il suffit alors que le Wendigo intervienne avec une justification crédible pour détourner l’attention et faire accuser un innocent.
Cet innocent avait peut-être une stratégie à long terme. Par exemple, il cherchait à stocker de la nourriture pour s’affranchir du système de faim dans les tours suivants. La carte Divination apporte des indices sur les cartes détenues, mais elle ne dévoile jamais les intentions. C’est là toute la subtilité du jeu.

## Page 25

SITUATION INTERRESSANTE : CARTE PILLIAGE
Condition de déclenchement :
- Avoir au moins un Point d'action disponible.
- Si la carte est jouée la nuit, l'action est effectuée anonymement
même si elle peut être déduite le lendemain. Si elle est jouée le
jour l'action est effectué aux yeux de tous.
- La carte à des avantages stratégique pour les deux rôles :
Survivant et Wendigo.

## Page 26

POUR LE WENDIGO
Avantage pour le Wendigo :
À l’approche de la fin de construction du rituel, voler une ressource à un joueur
permet d’en retarder l’achèvement.
Ensuite, si les joueurs commencent à souffrir de la faim, le Wendigo peut leur retirer
une nourriture pour leur faire perdre des PV, et utiliser cette ressource pour éviter
lui-même d’en perdre.
Enfin, s’il ne possède aucune ressource, le Wendigo peut faire semblant de
contribuer à la construction du rituel en jouant Pillage.

## Page 27

POUR LE SURVIVANT
Avantage pour le survivant :
Un paradoxe intéressant : Malgré son nom, la carte Pillage relève davantage de la coopération
entre survivants que de l’agression.
Un survivant disposant d’un excès de nourriture peut proposer à un autre de la lui prendre, afin
d’éviter qu’il ne subisse les effets de la faim.
De même, si un joueur possède une carte Construire mais pas la bonne ressource, il peut
« voler » un allié pour faire avancer le rituel dans un objectif de bien commun.

## Page 28

SITUATION INTERRESSANTE : CARTE RUSE OBSCURE
Condition de déclenchement :
- Avoir au moins un point d'action.
- C'est une carte à double effet un pour les survivants et un pour le Wendigo.
- Le Wendigo : sabote une ressource, aucun joueur ne peut la récolter pendant une nuit et un jour.
- Le joueur peut découvrir les actions d'un autre durant la nuit, seul le joueur qui à poser ruse obscure à accès à ces informations.

## Page 29

POUR LE WENDIGO
Avantage pour le Wendigo :
Saboter une ressource peut s’avérer très utile en début de partie pour ralentir la
progression du rituel, ou en fin de partie pour empêcher sa finalisation.
Le Wendigo peut également saboter la nourriture, mais cela touche tous les joueurs, y
compris lui-même. Il doit donc agir avec discernement.
Par exemple, il peut accumuler de la nourriture, puis saboter la ressource, devenant le
seul à pouvoir se nourrir pendant que les autres s’affaiblissent.

## Page 30

POUR LE SURVIVANT
Avantage pour le survivant :
Ruse Obscure révèle les actions d’un joueur pendant la nuit. Utilisée au bon moment, elle
peut dévoiler l’identité du Wendigo, en particulier lorsqu’il reste peu de survivants, ce qui
augmente les chances de tomber sur lui.
Cependant, seul le joueur qui la joue connaît les informations obtenues. Il doit donc savoir
bien les transmettre, car rien n’empêche le Wendigo de mentir, de prétendre avoir joué Ruse
Obscure lui aussi, et d'accuser en retour pour semer le doute.

## Page 31

SITUATION INTERRESSANTE : CARTE SILENCE
Condition de déclenchement :
- Avoir au moins un point d'action.
- Étant donné que les joueurs peuvent discuter seulement la journée, la carte n'est pas utile pour la nuit.
- La carte à des avantages stratégique pour les deux rôles : Survivant et Wendigo.

## Page 32

POUR LE WENDIGO
Avantage pour le Wendigo :
La carte Silence lui permet de réduire au silence un joueur qui émet des soupçons à
son encontre.
En phase de vote, cela diminue les risques d’être accusé. Mais attention : mal utilisée,
cette carte peut se retourner contre lui.
Si le Wendigo fait taire un joueur ayant à la fois des soupçons et des arguments solides,
cela peut être perçu comme un aveu de culpabilité.

## Page 33

POUR LE SURVIVANT
Avantage pour le survivant :
Faire taire le Wendigo est évidemment stratégique, surtout lorsqu’un survivant est certain de
son identité grâce à la carte Ruse Obscure.
Mais il peut aussi être utile de réduire au silence un autre survivant jugé dans l’erreur. En
effet, un allié qui se trompe peut être aussi dangereux qu’un Wendigo manipulateur.
Enfin, par vengeance personnelle ou simple amusement, un survivant peut faire taire un autre
un élément fun qui ajoute du sel à la partie.

## Page 34

SITUATION INTERRESSANTE : CARTE PRIME DE SANG
Condition de déclenchement :
- Avoir posé la carte face cachée en amont.
- Subir un point de dégât.
- La carte à des avantages stratégiques pour les deux rôles.

## Page 35

POUR LE WENDIGO
Avantage pour le Wendigo :
Le Wendigo est le seul à pouvoir attaquer… et s’attaquer lui-même. La carte Prime de Sang lui
offre plusieurs usages tactiques.
S’il lui manque deux ressources pour jouer son action Leurre, il peut jouer Prime de Sang et se
blesser volontairement pendant la nuit.
Cela produit un double effet :
• Il gagne deux ressources, qu’il peut ensuite utiliser avec Leurre pour simuler sa
participation au rituel.
• Il devient moins suspect, puisque sa perte de PV donne l’impression qu’il a été attaqué,
comme un simple survivant. De plus, il a récolté deux ressources dans la nuit, donc pour les
autres joueurs, il a utilisé ses deux PA pour ça.

## Page 36

POUR LE SURVIVANT
Avantage pour le survivant :
En fin de partie, Prime de Sang devient une carte aussi précieuse que périlleuse pour un survivant. Lorsque le Wendigo est encore en vie et que les survivants sont peu nombreux, la tentation est forte de s’infliger des dégâts pour récupérer rapidement deux ressources et tenter de terminer le rituel.
Mais à ce stade, les PV sont généralement bas, et la moindre erreur peut être fatale. Il faut donc évaluer précisément le risque.
La carte peut aussi être utilisée pour contrer une stratégie de Leurre : en effet, les fausses ressources placées avec Leurre ne sont révélées qu’à la fin du rituel, lorsqu’on découvre qu’il contenait des ressources factices.
D’où l’importance de choisir le bon moment pour jouer Prime de Sang, afin d’éviter une victoire sabotée par le Wendigo.

## Page 37

SITUATION INTERRESSANTE : CARTE SACRIFICE
Condition de déclenchement :
- Avoir posé en amont la carte face cachée.
- Le joueur désigné doit être attaqué.
- La carte à des avantages stratégiques pour les deux rôles.

## Page 38

POUR LE WENDIGO
Avantage pour le Wendigo : La carte Sacrifice permet au Wendigo de gagner la confiance d’un survivant, un atout précieux pour les phases de vote.
Il peut poser Sacrifice sur un joueur, prétendant vouloir le protéger… puis l’attaquer lui-même pendant la nuit.
Au réveil, le survivant pense avoir été sauvé par le Wendigo, qui apparaît alors comme un allié. Ce stratagème permet au Wendigo de s’innocenter et de manipuler le vote à son avantage.

## Page 39

POUR LE SURVIVANT
Sacrifice pour le survivant : préserver l’équilibre du groupe.
Lorsqu’un survivant est certain de l’innocence d’un allié grâce à la carte Ruse Obscure ou à un comportement irréprochable il peut choisir de jouer Sacrifice sur lui et ainsi le protéger.
Si le joueur dispose de plus de PV que son allié affaibli, il peut absorber les dégâts à sa place pour maintenir la supériorité numérique lors des votes.
Un choix risqué, mais potentiellement décisif pour empêcher le Wendigo de prendre le dessus.

## Page 40

INDEX CARTES

## Page 41

CARTES EFFETS IMMEDIATS
FACE : En haut, le titre ATTAQUE GROUPÉE en lettres majuscules blanches. Illustration centrale : deux flèches croisées avec pointes blanches et plumes rouges, encerclées par des formes circulaires et motifs rouges.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Déclenche une phase de vote avec un temps limité à 1 minute, durant laquelle les joueurs peuvent discuter et voter. À la fin du décompte, les résultats sont révélés et le joueur ayant obtenu le plus de votes subit 2 points de dégâts. Si la carte est jouée durant la nuit, le vote sera déclenché au début du jour suivant.

## Page 42

CARTES EFFETS IMMEDIATS
FACE : Le titre SOIN DE GROUPE s’affiche en haut en lettres capitales blanches. L’illustration centrale représente un cœur rouge stylisé, entouré de quatre cercles blancs aux contours jaunes, positionnés en croix autour du cœur, suggérant une énergie collective ou un effet d’équipe.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Similaire à attaque groupée, cette carte déclenche un vote avec une discussion chronométrée de 1 minute. Le joueur désigné par la majorité reçoit un soin de +2 PV. Si elle est jouée la nuit, le vote est déclenché au début du jour suivant.

## Page 43

CARTES EFFETS IMMEDIATS
FACE : Le haut de la carte affiche le titre DIVINATION en lettres majuscules blanches. L’illustration centrale présente quatre cercles blancs interconnectés par des lignes courbes jaunes et blanches formant une configuration symétrique, évoquant un réseau mystique.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Chaque joueur révèle deux cartes de sa main à l’ensemble des participants de manière aléatoire. Si la carte est jouée durant la nuit, la révélation est effectuée au début du jour suivant.

## Page 44

CARTES EFFETS IMMEDIATS
FACE : Le haut de la carte affiche PILLAGE en lettres majuscules blanches. Illustration centrale : une cible stylisée composée de cercles concentriques jaunes avec des croix blanches en forme de viseur, évoquant un repérage tactique.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Permet au joueur qui l’utilise de choisir un adversaire et de lui dérober une ressource de son choix.

## Page 45

CARTES EFFETS IMMEDIATS
FACE : En haut, le titre SILENCE s’affiche en lettres majuscules blanches. L’illustration centrale montre un personnage stylisé (tête ronde, corps simplifié), avec un X blanc croisé sur la bouche, symbolisant l’interdiction de parler.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Le joueur ciblé par cette carte ne peut ni s’exprimer ni voter pendant une journée entière. Si la carte est jouée pendant la nuit, elle s'active au tour suivant.

## Page 46

CARTES EFFETS IMMEDIATS
FACE : Le haut de la carte affiche le titre COUP D’ŒIL en lettres majuscules blanches. Au centre, un œil stylisé à pupille jaune et iris blanc se détache, entouré de lignes rayonnantes jaune et brun clair, évoquant l’intuition ou la perception.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Permet de consulter secrètement une carte face cachée appartenant à un autre joueur.

## Page 47

CARTES EFFETS IMMEDIATS
FACE : Le titre FUITE OU COMBAT apparaît en haut en lettres capitales blanches, un personnage stylisé en mouvement, courant vers la gauche, dessiné en blanc avec des touches jaunes dynamiques. En bas à droite, deux flèches croisées, blanches et jaunes, évoquent un choix stratégique entre action et retrait.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Si le joueur est le Wendigo, il inflige 1 point de dégât à un joueur ciblé. Si le joueur est un survivant, il ne subit aucun dégât s’il est attaqué durant ce tour.

## Page 48

CARTES EFFETS IMMEDIATS
FACE : Le haut de la carte affiche OFFRANDE en lettres capitales blanches, montrant un totem formé de trois visages empilés, un pilon de viande est visible à gauche du totem, tandis qu’une bûche de bois figure à sa droite. Évoquant un rituel sacré ou une scène cérémonielle sur fond brun foncé.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Permet au joueur de sélectionner une ressource de sa propre réserve et de l’ajouter au rituel central.

## Page 49

CARTES EFFETS IMMEDIATS
FACE : En haut, le titre MOTIVATION est inscrit en lettres majuscules blanches. Au centre, quatre flèches stylisées jaunes et blanches orientées vers la droite et vers le bas évoquent la dynamique, la volonté d’agir ou l’accélération d’une action.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Ajoute +1 PA au joueur qui joue cette carte. (cette carte n'utilise pas de PAs).

## Page 50

CARTES EFFETS IMMEDIATS
FACE : Le titre RUSE OBSCURE est inscrit en haut en lettres capitales blanches. L’illustration centrale représente un croissant de lune jaune-blanc stylisé, symbole de nuit, flanqué de deux flèches blanches pointant vers le bas. En bas de la carte, une silhouette jaune-blanche aux bras levés évoque un individu déclenchant ou subissant l’effet de la carte.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Révèle toutes les actions de la nuit d'un joueur ou sabote une ressource pendant un cycle complet.

## Page 51

CARTES EFFETS IMMEDIATS
FACE : Le titre ANTI SABOTAGE est inscrit en haut en lettres majuscules blanches. Au centre, un symbole de cible, entouré de flèches blanches formant une aura de protection. Renforçant l’idée d’un rempart contre l’agression ou les manipulations adverses.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Supprime 1 sabotage pour 1 type de ressource.

## Page 52

CARTES EFFETS IMMEDIATS
FACE : Le titre PIÈGE DÉTRUIT s’affiche en haut en lettres majuscules blanches. L’illustration centrale montre un piège, barré par un X rouge vif, évoquant la destruction ou la neutralisation du dispositif.
DOS : Fond marron foncé, deux flèches jaunes croisées en X au centre, entourées de motifs géométriques jaunes (zigzags, triangles).
BORDURE : Motifs géométriques jaunes sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Détruit l’ensemble des cartes Piège (Trap) actuellement en jeu, y compris celles contrôlées par le joueur qui utilise cet effet.

## Page 53

CARTES FACE CACHEES
FACE : En haut de la carte, le titre PRIME DE SANG apparaît en lettres capitales blanches. Au centre, une illustration stylisée d’un cœur brisé aux contours blancs, traversé à la verticale et à l’horizontale par une flèche blanche pointant vers le bas. En bas de la carte figurent deux éléments symbolisant la ressource : un pilon de viande à gauche et une bûche de bois à droite, évoquant une forme d’échange ou de contrepartie.
DOS : Fond marron foncé, deux flèches bleues orientées en sens opposés (gauche et droite) au centre, entourées de motifs géométriques bleus (zigzags, triangles).
BORDURE : Motifs géométriques bleus sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Lorsque le joueur est attaqué, il subit +1 dégât, mais obtient immédiatement 2 ressources de son choix depuis la pile commune. La carte est ensuite détruite.

## Page 54

CARTES FACE CACHEES
FACE : Le titre SACRIFICE s’affiche en haut en lettres majuscules blanches. Illustration centrale : un personnage stylisé est encerclé par des lignes ondulées brun foncé. À gauche, une flèche blanche pointe vers le personnage, suggérant un choix ou une désignation.
DOS : Fond marron foncé, deux flèches bleues orientées en sens opposés (gauche et droite) au centre, entourées de motifs géométriques bleus (zigzags, triangles).
BORDURE : Motifs géométriques bleus sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Le joueur désigne un autre joueur qu’il souhaite protéger. Si ce dernier subit des dégâts, le joueur protecteur les reçoit à sa place. La carte est ensuite détruite.

## Page 55

CARTES FACE CACHEES
FACE : Le haut de la carte affiche PIÈGE en lettres capitales blanches. L’illustration centrale montre un filet suspendu, symbolisant une embuscade ou une capture.
DOS : Fond marron foncé, deux flèches bleues orientées en sens opposés (gauche et droite) au centre, entourées de motifs géométriques bleus (zigzags, triangles).
BORDURE : Motifs géométriques bleus sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Réduit de 1 PV les dégâts subis lors d’une attaque. La carte est détruite après activation.

## Page 56

CARTES FACE CACHEES
FACE : En haut de la carte figure le titre ANTI VOL en lettres capitales blanches. Elle est ornée d’un imposant symbole central, barré d’un X rouge éclatant. Au bas de la carte, deux illustrations stylisées : à gauche, un pilon de viande ; à droite, une bûche de bois. Ces éléments renforcent l’idée qu’aucune ressource ne peut être ciblée.
DOS : Fond marron foncé, deux flèches bleues orientées en sens opposés (gauche et droite) au centre, entourées de motifs géométriques bleus (zigzags, triangles).
BORDURE : Motifs géométriques bleus sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Si un joueur tente de voler une ressource, la tentative échoue et la carte est détruite.

## Page 57

CARTES FACE CACHEES
FACE : Le titre DOUBLE RATION apparaît en haut en lettres majuscules blanches. L’illustration centrale montre deux pilons de viande, posés côte à côte, symbolisant une abondance de ressources.
DOS : Fond marron foncé, deux flèches bleues orientées en sens opposés (gauche et droite) au centre, entourées de motifs géométriques bleus (zigzags, triangles).
BORDURE : Motifs géométriques bleus sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : À chaque action de récolte de nourriture (Ressource Nourriture), le joueur obtient +1 nourriture supplémentaire. La carte est détruite après deux tours.

## Page 58

CARTES FACE CACHEES
FACE : Le titre BOIS BONUS figure en haut de la carte en lettres majuscules blanches. L’illustration centrale montre deux bûches bleu-blanc, stylisé, posé côte à côte. Elles sont entourées de flèches brunes et de lignes ondulées, montrant un bonus actif.
DOS : Fond marron foncé, deux flèches bleues orientées en sens opposés (gauche et droite) au centre, entourées de motifs géométriques bleus (zigzags, triangles).
BORDURE : Motifs géométriques bleus sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : À chaque action de récolte de bois (Ressource Bois), le joueur reçoit +1 bois supplémentaire. La carte est détruite après deux tours.

## Page 59

CARTES FACE CACHEES
FACE : Le haut de la carte présente le titre BAGARRE en lettres capitales blanches. Au centre, trois flèches blanches à pointes bleues orientées dans des directions différentes forment un triangle, évoquant un affrontement chaotique.
DOS : Fond marron foncé, deux flèches bleues orientées en sens opposés (gauche et droite) au centre, entourées de motifs géométriques bleus (zigzags, triangles).
BORDURE : Motifs géométriques bleus sur les côtés gauche et droit, dans un style tribal.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Lors de chaque attaque (Attaque Groupée ou Attaque du Wendogo), le joueur inflige +1 dégât supplémentaire. La carte est détruite après sa première utilisation.

## Page 60

Cartes Ressources
FACE : En haut, le titre RESSOURCE est inscrit en lettres capitales blanches. L’illustration centrale montre une bûche stylisée avec des contours blancs et accents roses.
DOS : Silhouette blanche et géométrique d’un cerf stylisé, représenté de profil, dont le dos montre l’appartenance de cette carte aux decks Ressource.
BORDURE : Motifs tribaux blancs sur les côtés verticaux, dans la continuité visuelle des autres cartes de type Ressource.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Récolte une unité de bois.

## Page 61

Cartes Ressources
FACE : Le haut de la carte affiche le titre RESSOURCE en lettres capitales blanches. L’illustration centrale représente deux bûches horizontales stylisées, posées côte à côte.
DOS : Silhouette blanche et géométrique d’un cerf stylisé, représenté de profil, dont le dos montre l’appartenance de cette carte aux decks Ressource.
BORDURE : Motifs tribaux blancs sur les côtés verticaux, dans la continuité visuelle des autres cartes de type Ressource.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Récolte deux unités de bois.

## Page 62

Cartes Ressources
FACE : Le titre RESSOURCE s’affiche en haut en lettres capitales blanches. L’illustration centrale représente un pilon de viande stylisé avec des contours blancs et accents roses.
DOS : Silhouette blanche et géométrique d’un cerf stylisé, représenté de profil, dont le dos montre l’appartenance de cette carte aux decks Ressource.
BORDURE : Motifs tribaux blancs sur les côtés verticaux, dans la continuité visuelle des autres cartes de type Ressource.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Récolte une unité de viande.

## Page 63

Cartes Ressources
FACE : Le haut affiche RESSOURCE en lettres capitales blanches. L’illustration centrale montre deux pilons de viande stylisés, croisés au centre de la carte, avec des contours roses et blancs qui les distinguent nettement.
DOS : Silhouette blanche et géométrique d’un cerf stylisé, représenté de profil, dont le dos montre l’appartenance de cette carte aux decks Ressource.
BORDURE : Motifs tribaux blancs sur les côtés verticaux, dans la continuité visuelle des autres cartes de type Ressource.
Infos : Effet unique pour tous les joueurs, en maintenant la carte appuyée du doigt, l’effet détaillé s’affiche à l’écran. Cette carte s’active par glisser-déposer sur le plateau de jeu.
Effet de la carte : Récolte deux unités de viandes.
