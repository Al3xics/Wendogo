# Wendigo — Game Design Document (English, text only)

Text of `Docs/GDD_Wendigo_EN.pdf` page by page, for searching and quick reading. The PDF (pictures, layout) is the reference;
the French original `Docs/GDD_Wendigo.pdf` is the source of truth for the rules.
Regenerate: `python Tools/Agent/gdd/to_text.py Docs/GDD_Wendigo_EN.pdf Docs/GDD_Wendigo_EN.md "Wendigo — Game Design Document (English, text only)"`.

## Page 1

Game Design Document
KMEID RALPH, BRAULT GABRIEL, FINDJI ARTHUR, NGANN YONN JOSUE ALEXANDRE, HASSANI AMINE, MALABAT LUCIE, ALLEMANDOU SAMRA, LUZOLO VALENTIN, MARTINHO ALEXIS, REVOL BUISSON Martin

## Page 2

GAME PITCH
Pitch:
In Wendigo, you play Survivors and a Wendigo hidden among them. Everyone knows their own role, but the others' identities stay secret. By day, players cooperate to survive, gather resources and prepare for the worst. But at nighƞall, masks may slip… and the monster may strike.
To win, the Survivors must complete the ritual that banishes the creature within 12 rounds (6 days + 6 nights) or kill the Wendigo. The beast wins by eliminating every Survivor or by surviving the 12 rounds without the ritual being completed.
Features:
Genre: Mobile card game.
Target audience: Board game / bluffing game fans.
Platforms: Android.
Engine: Unity 6.

## Page 3

3C: CHARACTER
Description: The player plays a Survivor or the Wendigo in a 4-player match (3 Survivors and one Wendigo). Each player has 2 action points per turn, 8 HP at the start, and a hand of 5 cards. A player who plays a card draws automatically so as to always hold 5 cards. Each draw is from a choice of 2 decks.
Movement: Characters have no physical body in a navigable space; each is shown by a portrait, an HP bar and a slot for playing cards. Gameplay relies solely on selecting contextual actions through a touch interface.
Mechanics: The player has a health bar and action points (AP). Each card played costs 1 AP and has an immediate effect. The player can draw from two decks: resources (wood/food) or actions (attack, defense, sabotage). The game alternates a day round and a night round; a round is complete once every living player has played. At night, a player cannot see the actions of the others.
Wendigo 3

## Page 4

3C: CHARACTER
agic Bullets
Metric Specs A
Health Points
8
5
Max cards in hand
Draw / cycle 4 cards (Resource or Action deck).
Action Points (AP) 4 AP per day/night cycle.
Turn length 45 (turn) ~1 min (vote).
Card played Action or defense, some
face-down.
Roles will be shown on the players' screens, giving
Role display
each one's identity.

## Page 5

3C: CONTROLLER
c Bullets
Description: The game is designed for mobile and relies entirely on a touch interface. All interactions use short taps, drags or long presses to show more information.
Controls: The player selects cards with a tap to read or play them, can drag a card onto a target (player, ritual, etc.), or use a long tap to enlarge a card and read its full effect. There is no free movement; actions are guided by on-screen contextual choices.
Wendigo 5

## Page 6

3C: CAMERA
Magic Bullets
Perspective: Fixed front-facing 2D view centered on a campfire. Characters are lined up around it, shown with their HP, AP and names. The scene is static but animated (day/night, flames, moon…).
UI: Three areas: Top: the other players' avatars and the ritual. Center: the user's own character (name, avatar, HP, resources, timer). Bottom: the player's hand (max 5 cards), color-coded, with drop zones.
Signs and Feedback:
https://docs.google.com/spreadsheets/d/1iTrEOvK0ELKJsuV0cNt_SgK9lg_blXdrB3LFn6El
-eg/edit?gid=0#gid=0
Wendigo 6 Camera in game

## Page 7

Mechanics

## Page 8

Roles and win conditions
2 Roles: Each player gets a randomly assigned role: 1 Wendigo and 3 Survivors.
Wendigo:
Survivors:
•
Kill the Survivors by bringing their HP to 0.
•
Bring the Wendigo's HP to 0.
•
Survive 12 rounds.
•
Complete the ritual within 12 rounds.

## Page 9

RITUAL
To win:
The Survivors must complete the ritual by spending X resources of each type with the ritual card.
When the required number of resources is reached, the Wendigo is defeated and the Survivors win the match.
Resources needed:
- 6 units of food.
- 6 units of wood.

## Page 10

HUNGER MANAGEMENT
Hunger:
•
Players are subject to hunger.
•
At the start of each day, if they do not have 1 food in stock, they lose 1 HP.
•
If they have a food, the food is destroyed but they lose no HP.
•
This resource therefore serves two purposes: building the ritual and feeding yourself.

## Page 11

DAY-NIGHT CYCLE
Day/Night:
The game alternates between 2 phases: Day and Night.
•
The game starts with the Day phase.
•
The previous night's actions are revealed during the day.
•
Once all players have played, they move on to the
next phase (night or day, alternating).
•
Each player has 45 seconds to play their turn.

## Page 12

DAY-NIGHT CYCLE
During the night phase, players act in turn, but their actions stay hidden. Only the next day, at dawn, do the consequences of those actions become visible: resources gained or lost, damage dealt, ritual progress, votes, etc. This system adds a degree of tactical uncertainty, heightening tension and doubt among the players.
At the start of each day phase, every player must consume 1 unit of food. If they have none, they automatically lose 1 HP, which increases the pressure on individual resource management.
The Wendigo's special actions:
Each night, the Wendigo gets two unique actions, shown as buttons, reserved for it alone:
Attack: a stealthy night action that deals damage to a targeted player.
Decoy: a permanent action available as soon as it holds exactly two resources (wood or food), leƫng it slip one or two fake resources into the ritual. This effect is invisible at the time and only shows when the Survivors think they have completed the ritual, sowing confusion and disarray.
These actions, costing 1 AP each, let the Wendigo use the night phase to sabotage or eliminate without being spotted at once. Night actions are a crucial strategic opportunity for the impostor player.

## Page 13

VOICE CHAT
In-game voice chat: Voice chat lets players exchange
advice freely, negotiate a shared strategy and
coordinate their actions in real time. For example, they can decide
together whether to focus on building the ritual or to go
hunting the Wendigo, depending on how the match unfolds.

## Page 14

ACTION POINTS AND DRAWING
The two decks from which the player
can choose to draw cards.
How a turn plays out: At the start of their turn, by day or by night, each player has 2 Action Points (AP) to spend.
1 AP lets you play a card from your hand. Every card costs 1 AP.
The player can also discard up to 2 cards to draw new ones, without spending AP.
If time runs out before the player has used their AP, their turn is skipped automatically.
1 2
At the end of their turn, the player must always have 5 cards in hand. So aŌer playing or discarding, they draw at once to refill their hand. They freely choose to draw from the Resource deck or the Action deck, as their strategy dictates.
1 = Resource deck. 2 = Action deck.

## Page 15

CARD TYPES
Immediate Action cards Resource cards Face-down cards
They are placed face-down in front of each player until their
instantly. They give you X
Their effects trigger
resources.
activation conditions are met.

## Page 16

HOW A MATCH PLAYS OUT
Round 1 – Day Phase
No hunger on day 1; it kicks in the next day so that players can gather food.
1) All players draw 5 cards: 3 Action cards and 2 Resource cards.

## Page 17

HOW A MATCH PLAYS OUT
Round 1 – Day Phase
The main goal of this first round is to set things up for the following
rounds.
Players have several options:
- Gather resources to strengthen their position.
- Start the ritual, if they hold the required cards.
- Set traps to protect themselves from the Wendigo's attacks.
- Call a vote, although this option is especially risky at this
stage, with no hard information yet.
For example: player 1, having played a face-down
card, will take no damage.

## Page 18

HOW A MATCH PLAYS OUT
Round 2 – Night Phase
The Wendigo can act very discreetly to cover its tracks, for example by attacking itself, in order to divert
suspicion and pass itself off as a victim in the next phase.
If it chooses to attack another player, it may avoid targeting the one who placed a face-down card, for fear the attack proves ineffective
or revealing. As for placing fake resources in the ritual, although this move is risky, it is subtler when
done in broad daylight, with every player watching. This tactical choice can sow doubt without raising immediate suspicion.
Meanwhile, the other players keep gathering resources, setting traps or contributing to the ritual, while watching for
suspicious behavior.
With the Peek action, you can look at another player's hand, which can prove decisive in spotting inconsistencies
or unmasking the Wendigo.

## Page 19

Strategic value of the cards
Some cards show their full value in specific situations. It is
therefore crucial to illustrate them well and explain their uses, as they are
what gives the game its strategic depth.
Their effectiveness naturally depends on the player's role. However,
each card was designed to stay useful whatever the role,
Survivor or Wendigo, to offer balanced and interesting tactical
options to both sides.

## Page 20

INTERESTING SITUATION: DIVINATION CARD
Trigger condition:
-
Have at least one Action Point.
-
The card's effects are only visible by day.
-
All players except the one who plays the
Divination card reveal two random cards.
-
The card has strategic advantages for the Wendigo and
for the Survivors.
Wendigo 20

## Page 21

FOR THE WENDIGO
Advantage for the Wendigo:
The Divination card lets the Wendigo look at the other players' hands,
allowing it to refine its strategy.
For example, if the Wendigo sees that player 2 is weakened, it may plan to eliminate them
during the next night. By playing the Divination card, it discovers that this player holds
a trap, which changes the initial plans considerably.
Later, when a face-down card is placed on player 2's board, it is reasonable to
assume it is the trap identified earlier. This information pushes the Wendigo to
adjust its strategy, thus avoiding a risky attack.
Wendigo 21

## Page 22

FOR THE WENDIGO
Risks for the Wendigo: the strategic limits of the Divination card, which reveals only two cards picked at random from a player's hand. This restriction exposes the Wendigo to a partial, even misleading, reading of opponents' intentions.
Back to the previous example: the Wendigo sees that a player holds a trap, without knowing that a resource card is also in their hand. On the next turn, the resource, not the trap, is played.
Thinking the trap would be triggered, the Wendigo holds off his attack out of caution. A decision that costs him a crucial chance to eliminate an opponent.
Ironically, using Divination caused a strategic hesitation that might not have existed without this incomplete information.
Wendigo 22

## Page 23

FOR THE SURVIVOR
Benefits of the Divination card for the Survivor: The Divination card gives the Survivor valuable strategic potential. It can clear a player or gather solid clues to the identity of the Wendigo, depending on the context.
For example: the ritual has stalled for several turns. Players start talking: “I never draw the ritual building card.” “I don't have the resources needed.”
To sort truth from lies, the player plays Divination to check whether their claims are honest.
Result: player 3, who claimed he could not build, does hold the needed card. Another player holds two cards unrelated to the ritual, which does not fully clear him but feeds suspicion against him.
Wendigo 23

## Page 24

FOR THE SURVIVOR
Risk of false leads with the Divination card: Among Survivors, using the Divination card can sometimes lead to wrong interpretations. Relying only on what it reveals invites hasty judgments.
Take a player who simply made a poor strategic choice or acted on a personal logic others misread. If their actions do not clearly seem to help the Survivors win, suspicion may unfairly settle on them. Tempers flare: “Why didn't you build when you had the card in hand?”
All it takes then is for the Wendigo to step in with a credible excuse to divert attention and get an innocent accused.
That innocent may have had a long-term strategy. For example, they were stockpiling food to escape the hunger system in later turns. The Divination card gives clues about the cards held, but never reveals intentions. That is the game's whole subtlety.
Wendigo 24

## Page 25

INTERESTING SITUATION: PILLAGE CARD
Trigger condition:
-
Have at least one action point available.
-
If the card is played at night, the action is anonymous,
even if it can be deduced the next day. If it is played by
day, the action is done in plain sight.
-
The card has strategic advantages for both roles:
Survivor and Wendigo.
Wendigo 25

## Page 26

FOR THE WENDIGO
Advantage for the Wendigo:
As the ritual nears completion, stealing a resource from a player
delays its completion.
Then, if players start to go hungry, the Wendigo can take
some food from them to make them lose HP, and use that resource to avoid
losing any himself.
Finally, if he has no resources, the Wendigo can pretend to
contribute to the ritual by playing Pillage.
Wendigo 26

## Page 27

FOR THE SURVIVOR
Advantage for the Survivor:
An interesting paradox: Despite its name, the Pillage card is more about cooperation
between Survivors than aggression.
A Survivor with surplus food can invite another to take it from them, so as
to spare them the effects of hunger.
Likewise, if a player holds a Build card but not the right resource, they can
“steal” from an ally to advance the ritual for the common good.
Wendigo 27

## Page 28

INTERESTING SITUATION: DARK TRICK CARD
Trigger condition:
-
Have at least one action point.
-
It is a dual-effect card: one for the Survivors and one for the Wendigo.
-
The Wendigo: sabotages a resource; no player can gather it for one night and one day.
-
The player can discover another player's actions during the night; only the player who played Dark Trick has access to this information.
Wendigo 28

## Page 29

FOR THE WENDIGO
Advantage for the Wendigo:
Sabotaging a resource can be very useful early in the game to slow down the
ritual's progress, or late in the game to prevent its completion.
The Wendigo can also sabotage food, but this affects all players,
himself included. He must therefore act wisely.
For example, he can stockpile food, then sabotage the resource, becoming the
only one able to eat while the others weaken.
Wendigo 29

## Page 30

FOR THE SURVIVOR
Advantage for the Survivor:
Dark Trick reveals a player's actions during the night. Used at the right time, it
can expose the Wendigo's identity, especially when few Survivors remain, which
raises the odds of landing on him.
However, only the player who plays it knows what it reveals. They must therefore know how
to pass it on well, since nothing stops the Wendigo from lying, claiming he also played Dark
Trick, and accusing in return to sow doubt.
Wendigo 30

## Page 31

INTERESTING SITUATION: SILENCE CARD
Trigger condition:
-
Have at least one action point.
-
Since players can only talk during the day, the card is of no use at night.
-
The card has strategic advantages for both roles: Survivor and Wendigo.
Wendigo 31

## Page 32

FOR THE WENDIGO
Advantage for the Wendigo:
The Silence card lets him silence a player who voices suspicions
about him.
In the voting phase, this lowers the risk of being accused. But beware: if misused,
this card can backfire on him.
If the Wendigo silences a player who has both suspicions and solid arguments,
it may be seen as an admission of guilt.
Wendigo 32

## Page 33

FOR THE SURVIVOR
Advantage for the Survivor:
Silencing the Wendigo is obviously strategic, especially when a Survivor is sure of
his identity thanks to the Dark Trick card.
But it can also help to silence another Survivor deemed to be wrong. Indeed,
an ally who is mistaken can be as dangerous as a manipulative Wendigo.
Finally, out of personal revenge or simple fun, a Survivor can silence another:
a fun element that adds spice to the game.
Wendigo 33

## Page 34

INTERESTING SITUATION: BLOOD BOUNTY CARD
Trigger condition:
-
Have placed the card face-down beforehand.
-
Take one point of damage.
-
The card has strategic advantages for both roles.
Wendigo 34

## Page 35

FOR THE WENDIGO
Advantage for the Wendigo:
The Wendigo is the only one who can attack… and attack himself. The Blood Bounty card gives him
several tactical uses.
If he lacks two resources to play his Decoy action, he can play Blood Bounty and
wound himself on purpose during the night.
This has a double effect:
•
He gains two resources, which he can then use with Decoy to fake his
part in the ritual.
•
He becomes less suspect, since his HP loss makes it look like he was attacked,
like an ordinary Survivor. Moreover, he gathered two resources during the night, so to the
other players, he spent his two AP on that.
Wendigo 35

## Page 36

FOR THE SURVIVOR
Advantage for the Survivor:
Late in the game, Blood Bounty becomes a card as precious as it is perilous for a Survivor. When the Wendigo is still alive and few Survivors remain, it is tempting to take damage to quickly gain two resources and try to finish the ritual.
But at this stage, HP is usually low, and the slightest mistake can be fatal. So the risk must be weighed carefully.
The card can also be used to counter a Decoy strategy: indeed, fake resources placed with Decoy are only revealed when the ritual ends, when it turns out that it contained fake resources.
Hence the importance of choosing the right moment to play Blood Bounty, to avoid a victory sabotaged by the Wendigo.
Wendigo 36

## Page 37

INTERESTING SITUATION: SACRIFICE CARD
Trigger condition:
- Have placed the card face-down beforehand.
- The chosen player must be attacked.
- The card has strategic advantages for both roles.
Wendigo 37

## Page 38

FOR THE WENDIGO
Advantage for the Wendigo: The Sacrifice card lets the Wendigo win a Survivor's trust, a valuable asset in voting phases.
He can play Sacrifice on a player, claiming to protect them… then attack them himself during the night.
On waking, the Survivor thinks they were saved by the Wendigo, who then appears to be an ally. This ploy lets the Wendigo clear himself and sway the vote in his favor.
Wendigo 38

## Page 39

FOR THE SURVIVOR
Sacrifice for the Survivor: keeping the group balanced.
When a Survivor is sure of an ally's innocence thanks to the Dark Trick card or to flawless behavior, they can choose to play Sacrifice on them and so protect them.
If the player has more HP than their weakened ally, they can take the damage in their place to keep the numerical edge during votes.
A risky choice, but potentially decisive to stop the Wendigo from gaining the upper hand.
Wendigo 39

## Page 40

CARD INDEX

## Page 41

IMMEDIATE EFFECT CARDS
FRONT: At the top, the title GROUP ATTACK (printed ATTAQUE GROUPÉE) in white capitals. Central illustration: two crossed arrows with white tips and red feathers, encircled by round shapes and red patterns.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, surrounded by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: One effect for all players, hold your finger on the card to show its detailed effect on screen. This card is activated by dragging and dropping it onto the board.
Card effect: Triggers a vote phase limited to 1 minute, during which players can discuss and vote. When the countdown ends, the results are revealed and the player with the most votes takes 2 points of damage. If the card is played at night, the vote is triggered at the start of the next day.

## Page 42

IMMEDIATE EFFECT CARDS
FRONT: The title GROUP HEAL (printed SOIN DE GROUPE) appears at the top in white capitals. The central illustration shows a stylized red heart, surrounded by four white circles with yellow outlines, set in a cross around the heart, suggesting collective energy or a team effect.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, surrounded by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: One effect for all players, hold your finger on the card to show its detailed effect on screen. This card is activated by dragging and dropping it onto the board.
Card effect: Like Group Attack, this card triggers a vote with a 1- minute timed discussion. The player chosen by the majority receives +2 HP of healing. If played at night, the vote is triggered at the start of the next day.

## Page 43

IMMEDIATE EFFECT CARDS
FRONT: The top of the card shows the title DIVINATION in white capital letters. The central art shows four white circles linked by curved yellow and white lines in a symmetrical layout, suggesting a mystical network.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, framed by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Each player reveals two random cards from their hand to all players. If the card is played at night, the reveal happens at the start of the next day.

## Page 44

IMMEDIATE EFFECT CARDS
FRONT: The top of the card shows PILLAGE in white capital letters. Central art: a stylized target of concentric yellow circles with white crosshair-shaped crosses, suggesting tactical scouting.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, framed by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: The player who uses it picks an opponent and steals one resource of their choice from them.

## Page 45

IMMEDIATE EFFECT CARDS
FRONT: At the top, the title SILENCE appears in white capital letters. The central art shows a stylized figure (round head, simple body) with a white X across its mouth, symbolizing a ban on speaking.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, framed by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: The player targeted by this card can neither speak nor vote for one full day. If the card is played at night, it takes effect on the next turn.

## Page 46

IMMEDIATE EFFECT CARDS
FRONT: The top of the card shows the title PEEK (printed COUP D’ŒIL) in white capital letters. In the center is a stylized eye with a yellow pupil and white iris, surrounded by radiating yellow and light brown lines, suggesting intuition or perception.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, framed by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Lets the player secretly look at one face-down card belonging to another player.

## Page 47

IMMEDIATE EFFECT CARDS
FRONT: The title FIGHT OR FLIGHT (printed FUITE OU COMBAT) appears at the top in white capitals, above a stylized figure in motion running leŌ, drawn in white with dynamic yellow touches. Bottom right, two crossed arrows, white and yellow, suggest a strategic choice between acting and retreating.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, framed by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: If the player is the Wendigo, they deal 1 damage to a targeted player. If the player is a Survivor, they take no damage if attacked during this turn.

## Page 48

IMMEDIATE EFFECT CARDS
FRONT: The top of the card shows OFFERING (printed OFFRANDE) in white capitals, above a totem of three stacked faces, with a meat drumstick to its leŌ and a wood log to its right. It evokes a sacred ritual or ceremonial scene on a dark brown background.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, framed by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Lets the player pick a resource from their own supply and add it to the central ritual.

## Page 49

IMMEDIATE EFFECT CARDS
FRONT: At the top, the title MOTIVATION is written in white capital letters. In the center, four stylized yellow and white arrows pointing right and down evoke momentum, the will to act, or a sped-up action.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, framed by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Gives +1 AP to the player who plays this card. (This card costs no AP.)

## Page 50

IMMEDIATE EFFECT CARDS
FRONT: The title DARK TRICK (printed RUSE OBSCURE) is written at the top in white capitals. The central art shows a stylized yellow-white crescent moon, a symbol of night, flanked by two white arrows pointing down. At the bottom, a yellow-white silhouette with raised arms evokes someone triggering or suffering the card’s effect.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, framed by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Reveals all of one player’s night actions, or sabotages a resource for one full cycle.

## Page 51

IMMEDIATE EFFECT CARDS
FRONT: The title ANTI SABOTAGE is written at the top in white capital letters. In the center, a target symbol surrounded by white arrows forming a protective aura, reinforcing the idea of a shield against attacks or enemy schemes.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, framed by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Removes 1 sabotage from 1 resource type.

## Page 52

IMMEDIATE EFFECT CARDS
FRONT: The title TRAP BREAKER (printed PIÈGE DÉTRUIT) appears at the top in white capital letters. The central art shows a trap crossed out by a bright red X, suggesting the device is destroyed or disabled.
BACK: Dark brown background, two yellow arrows crossed in an X at the center, framed by yellow geometric patterns (zigzags, triangles).
BORDER: Yellow geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Destroys every Trap card currently in play, including those controlled by the player using this effect.

## Page 53

FACE-DOWN CARDS
FRONT: At the top of the card, the title BLOOD BOUNTY (printed PRIME DE SANG) appears in white capitals. In the center, a stylized broken heart with white outlines, crossed vertically and horizontally by a white arrow pointing down. At the bottom, two items stand for the resources: a meat drumstick on the leŌ and a wood log on the right, suggesting a trade or compensation.
BACK: Dark brown background, two blue arrows pointing in opposite directions (leŌ and right) at the center, framed by blue geometric patterns (zigzags, triangles).
BORDER: Blue geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: When the player is attacked, they take +1 damage, but immediately get 2 resources of their choice from the common pile. The card is then destroyed.

## Page 54

FACE-DOWN CARDS
FRONT: The title SACRIFICE appears at the top in white capital letters. Central art: a stylized figure encircled by dark brown wavy lines. On the leŌ, a white arrow points at the figure, suggesting a choice or a designation.
BACK: Dark brown background, two blue arrows pointing in opposite directions (leŌ and right) at the center, framed by blue geometric patterns (zigzags, triangles).
BORDER: Blue geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: The player names another player they want to protect. If that player takes damage, the protector takes it in their place. The card is then destroyed.

## Page 55

FACE-DOWN CARDS
FRONT: The top of the card shows TRAP (printed PIÈGE) in white capitals. The central art shows a hanging net, symbolizing an ambush or a capture.
BACK: Dark brown background, two blue arrows pointing in opposite directions (leŌ and right) at the center, framed by blue geometric patterns (zigzags, triangles).
BORDER: Blue geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Reduces the damage taken from an attack by 1 HP. The card is destroyed once triggered.

## Page 56

FACE-DOWN CARDS
FRONT: At the top of the card is the title ANTI-THEFT (printed ANTI VOL) in white capitals. It bears a large central symbol, crossed out by a bright red X. At the bottom, two stylized pictures: a meat drumstick on the leŌ, a wood log on the right. They reinforce the idea that no resource can be targeted.
BACK: Dark brown background, two blue arrows pointing in opposite directions (leŌ and right) at the center, framed by blue geometric patterns (zigzags, triangles).
BORDER: Blue geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: If a player tries to steal a resource, the attempt fails and the card is destroyed.

## Page 57

FACE-DOWN CARDS
FRONT: The title DOUBLE RATION appears at the top in white capital letters. The central art shows two meat drumsticks side by side, symbolizing plentiful resources.
BACK: Dark brown background, two blue arrows pointing in opposite directions (leŌ and right) at the center, framed by blue geometric patterns (zigzags, triangles).
BORDER: Blue geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Each time the player gathers food (Food Resource), they get +1 extra food. The card is destroyed aŌer two turns.

## Page 58

FACE-DOWN CARDS
FRONT: The title BONUS WOOD (printed BOIS BONUS) is at the top of the card in white capital letters. The central art shows two stylized blue-white logs side by side, surrounded by brown arrows and wavy lines that show an active bonus.
BACK: Dark brown background, two blue arrows pointing in opposite directions (leŌ and right) at the center, framed by blue geometric patterns (zigzags, triangles).
BORDER: Blue geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Each time the player gathers wood (Wood Resource), they get +1 extra wood. The card is destroyed aŌer two turns.

## Page 59

FACE-DOWN CARDS
FRONT: The top of the card shows the title BRAWL (printed BAGARRE) in white capitals. In the center, three white arrows with blue tips, pointing in different directions, form a triangle, evoking a chaotic clash.
BACK: Dark brown background, two blue arrows pointing in opposite directions (leŌ and right) at the center, framed by blue geometric patterns (zigzags, triangles).
BORDER: Blue geometric patterns on the leŌ and right sides, in a tribal style.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: On each attack (Group Attack or Wendigo Attack), the player deals +1 extra damage. The card is destroyed aŌer its first use.

## Page 60

Resource Cards
FRONT: At the top, the title RESOURCE (printed RESSOURCE) is written in white capitals. The central art shows a stylized log with white outlines and pink accents.
BACK: White geometric silhouette of a stylized stag in profile; this back marks the card as part of the Resource decks.
BORDER: White tribal patterns on the vertical sides, visually consistent with the other Resource cards.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Gathers one unit of wood.

## Page 61

Resource Cards
FRONT: The top of the card shows the title RESOURCE (printed RESSOURCE) in white capitals. The central art shows two stylized horizontal logs side by side.
BACK: White geometric silhouette of a stylized stag in profile; this back marks the card as part of the Resource decks.
BORDER: White tribal patterns on the vertical sides, visually consistent with the other Resource cards.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Gathers two units of wood.

## Page 62

Resource Cards
FRONT: The title RESOURCE (printed RESSOURCE) appears at the top in white capitals. The central art shows a stylized meat drumstick with white outlines and pink accents.
BACK: White geometric silhouette of a stylized stag in profile; this back marks the card as part of the Resource decks.
BORDER: White tribal patterns on the vertical sides, visually consistent with the other Resource cards.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Gathers one unit of meat.

## Page 63

Resource Cards
FRONT: The top shows RESOURCE (printed RESSOURCE) in white capitals. The central art shows two stylized meat drumsticks crossed in the middle of the card, with pink and white outlines that make them stand out clearly.
BACK: White geometric silhouette of a stylized stag in profile; this back marks the card as part of the Resource decks.
BORDER: White tribal patterns on the vertical sides, visually consistent with the other Resource cards.
Info: Same effect for all players, hold the card down with a finger to show its detailed effect on screen. Drag and drop this card onto the board to activate it.
Card effect: Gathers two units of meat.

## Page 64

ROADMAP
March 2027 – March 2028

## Page 65

ROADMAP: PRIORITIES
The order follows one question: what stops a player from having a good match today?
1. Geƫng a match at all
Wendigo needs exactly 4 players online at once, on phones whose connections drop. Bots that fill empty seats, reconnection aŌer a drop, surviving the host leaving, and quick match come first: without them the best content goes unplayed. 2. The first match
Hidden roles, night secrecy and 25 cards are a lot to learn. An interactive tutorial against bots, then a practice mode, turns curious downloads into players. 3. True localization
The English release still shows French titles and rules printed on the card art. Textless art with the name and rules drawn as text fixes English for good and lets the team rebalance a card without redrawing it. 4. Stronger feedback
Players should read the board without reading the log: a dawn recap, targeting arrows, a visual vote, VFX and animations for each card, clear turn and timer signals. 5. New mechanics
Roles, cards and modes add depth, but only once match data (win rate per side, card use, match length) shows what the game needs. Before that, new rules risk breaking the balance.
Wendigo 65

## Page 66

ROADMAP: OVERVIEW
2027 2028
MAR APR MAY JUN JUL AUG SEP OCT NOV DEC JAN FEB MAR
PHASE 1 ∙ Foundations
PHASE 2 ∙ Anyone can play
PHASE 3 ∙ Readable & alive
PHASE 4 ∙ Depth & longevity
Reconnection, host leaving, textless card art, analytics, itch.io open beta
Bots, tutorial, quick match & invites, Google Play closed test
Dawn recap, visual vote, VFX & animations, accessibility, Play Store launch
New roles & cards, 5–6 player mode, quick chat, cosmetics, v2.0
Milestones
May 2027 Open beta v1.1 (itch.io)
Aug 2027 Closed test on Google Play
Nov 2027 Google Play launch v1.5
Mar 2028 v2.0 “Long Night”
Each phase ends with a public build. Bots and reconnection are tested with outside players before anything else: every later test needs full matches.
Wendigo 66

## Page 67

PHASE 1 ∙ MAR–MAY 2027: FOUNDATIONS
• Reconnection: a player who drops (call, app switch, network) gets their seat back for 60 s instead of leaving the match.
MILESTONE Open beta v1.1 on itch.io
• Host leaving: the match survives the host quiƫng (host migration, or a hosted server if the budget allows).
• True localization: textless card art; the card name and rules are drawn as text in the player's language (FR/EN). The menu card gallery uses the same cards.
Success metrics
• 90% of started matches reach an end screen
• Data: crash reports and analytics events per match (winner side, day reached, cards played, quits).
• No crash in 95% of sessions
• 50 testers from outside the team
• itch.io open beta (English-first APK) and a Discord server to collect feedback.
Wendigo 67

## Page 68

PHASE 2 ∙ JUN–AUG 2027: ANYONE CAN PLAY
• Bots: AI players fill empty seats, so 1 to 3 humans can start a match. The rules engine is plain C#, so a bot sends the same requests as a player; three levels, and a bot Wendigo that bluffs.
MILESTONE Closed test on Google Play
• Tutorial: a guided first match against bots (play, discard, night, vote, ritual), then a free practice mode.
Success metrics
• Quick match: public sessions joined in one tap, invite links for friends, a rematch button at the end screen.
• A match starts in under 60 s
• Google Play closed test: new personal developer accounts must run a closed test with at least 12 testers for 14 days before going public; this phase covers it.
• 70% of new players finish the tutorial
• Day-1 retention above 30%
Wendigo 68

## Page 69

PHASE 3 ∙ SEP–NOV 2027: READABLE & ALIVE
• Dawn recap: an animated summary of the night (who lost HP, ritual progress, revealed traps) instead of log lines.
MILESTONE Google Play launch v1.5
• Smarter UI: targeting arrows when dragging a card, a visual vote with avatars and live counts, clear turn, timer and AP signals.
• VFX & animations: one effect per card (attack slash, heal, trap snap, sabotage), character reactions, a stronger Wendigo reveal.
Success metrics
• Store rating of 4.2 or more
• Accessibility: color-blind safe icons, text size option, haptics, subtitles for every voice line.
• Players can name the night's events in tests
• Google Play launch: store page, trailer and screenshots in French and English.
• Average match under 20 min
Wendigo 69

## Page 70

PHASE 4 ∙ DEC 2027–MAR 2028: DEPTH & LONGEVITY
• New roles to prototype from the data: a Shaman (one reveal per match), a Hunter (one night kill), a Traitor helping the Wendigo.
MILESTONE v2.0 “Long Night” update
• New cards as an expansion, and balance changes driven by the win rate per side (target 40–55% for the Wendigo).
• 5–6 player mode with two Wendigos, if bots and quick match keep lobbies full.
Success metrics
• Wendigo win rate within 40–55%
• Quick chat and emotes for players without voice chat.
• Day-30 retention above 8%
• Cosmetics (card backs, character skins) with no gameplay advantage, and a winter event, “Long Night”. iOS feasibility study.
• Weekly players up 50% aŌer v2.0
Wendigo 70

## Page 71

ROADMAP: RISKS
Risk Answer
Not enough players online Bots fill seats (Phase 2); invites and rematch keep groups together; play-test evenings on Discord.
Mobile connections drop Reconnection and host leaving come first (Phase 1); network tests with lag and packet loss before every release.
Balance driŌs with new cards No new rule without a rules test; changes driven by match data; one balance patch per month.
Scope versus team time Each phase ships a public build; anything late moves to the next phase rather than delaying the build.
Store requirements Target Android API level kept current (API 36 required since Aug 2026); closed test planned in Phase 2.
Wendigo 71
