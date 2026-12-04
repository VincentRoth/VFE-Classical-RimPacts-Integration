# VFE Classical × RimPacts : plan de conception

Dossier de conception, **aucun code pour l'instant**. État au 02/12/2026. Dossier nommé `VFEClassical_RimPacts_Integration` (corrigé de `RimpPacts` le 02/12/2026).

Objectif : quand une république de VFE Classical est ralliée (les 3 sénateurs de la faction conquis), RimPacts doit la traiter comme une vraie alliée, puis en tirer des mécanismes plus riches. Trois niveaux, livrables séparément, chacun utilisable sans le suivant.

## 1. Constats (code lu, rien de testé en jeu)

### VFE Classical (`OskarPotocki.VFE.Classical`, 2787850474, `VFEC.dll`)
- `WorldComponent_Senators.GainFavorOf(pawn, faction)` : quand les 3 sénateurs sont conquis, il appelle `TryAffectGoodwillWith(joueur, +1000)`, met `Permanent[faction] = true`, ajoute les perks, copie l'idéoligion du joueur, et si les 3 républiques sont ralliées (`RepublicDef.United`) envoie la lettre « Republics United » (perk `VeniVidiVici`).
- L'alliance n'est **pas stockée** : trois postfix Harmony forcent `Faction.GoodwillWith` = 100, `CanChangeGoodwillFor` = false et `RelationKindWith` = Ally dès que `Permanent[faction]`.
- Les 3 factions : `VFEC_CentralRepublic`, `VFEC_WesternRepublic`, `VFEC_EasternRepublic` (héritent de `VFEC_RepublicBase`). Chacune a 3 sénateurs (`FactionExtension_SenatorInfo.numSenators`, `senatorPerks[i]`, `senatorResearch[i]`).
- API déjà utilisée par `VFEClassical_RepublicLectern\Source\VfecBridge.cs` : `IsRallied(faction)`, `FavoredCount`, `SenatorFactions()`.

### RimPacts (`wowgag.RimPacts`, 3762723122, `RimPacts.dll`)
- Aucune référence à VFEC (ni dans la DLL, ni dans les defs, patchs, docs).
- Le joueur est « allié » pour RimPacts **seulement s'il existe un `ActiveTreaty` `Rpt_Treaty_Alliance`** (`IsDeclaredAlly`). La puppet state est un cas à part (toujours alliée).
- API publique utile (`WorldComponent_RimPacts.Instance`) :
  - `SignTreaty(f, def, silent)` ;
  - `FormAllianceByTreaty(f)` : signe l'alliance **et** une non-agression permanente, envoie la lettre, journal ;
  - `IsDeclaredAlly(f)`, `GetTreaty(f, def)`, `HasTreaty` ;
  - `OffsetTrust(f, delta, reasonKey)` (la clé est une clé Keyed à fournir) ;
  - `GetRecord(f)` (confiance), `GetCourt(f)` → `CourtRecord` (`leaderFavor`, `members` : `CourtMember.role` 0 chancelier / 1 maréchal / 2 ministre du commerce, `favor`) ;
  - `CanBreakAlliance(f)` (public, déjà verrouillé pour les unions).
- Précédent à copier : `SignPuppetTreaties` signe NonAggression, Defense, Trade, Passage, Alliance avec `expireTick = -1` et `autoRenew = false`, puis verrouille leur rupture.
- Traité Alliance (`Treaties.xml`) : confiance ≥ 60, goodwill ≥ 75, sans durée. Défense : alliée déclarée + non-agression requise, 30 jours, 800 argent.
- Effets d'une alliance déclarée : appel aux armes (si elle est entraînée dans une guerre, réponse sous 24 h, **refuser brise l'alliance**), renforts quand vous attaquez, bloc de la guerre mondiale, aide régulière.
- Garde-fous de RimPacts : `Patch_RptGoodwill` (Prefix sur `TryAffectGoodwillWith`) peut plafonner ou bloquer le +1000 de VFEC ; `WorldComponent_RimPacts.RelationOverride` le laisse passer. `RptFactionBlacklist` (réglages) exclut des factions de la diplomatie.
- Cour : chaque faction a un chef + 3 courtisans (rôles 0, 1, 2) avec une faveur ; à faveur ≥ 60 : chancelier ×1,25 gain de confiance, maréchal ×1,15 renforts, ministre du commerce ±3 % prix, chef −10 sur les exigences de goodwill des traités.
- Union personnelle : `FormUnion(Faction, Pawn, float)` **privée**, déclenchée par une crise de succession après mariage ; une seule à la fois ; exclut Empire, factions orbitales, puppet state, pirates ; alliance et pactes non rompables, la faction rejoint vos guerres et votre bloc, jauge de stabilité (départ 50, rupture à 0).

### Lectern (`dibolic.VFEClassical.RepublicLectern`)
- `LecternPanelDef` + `LecternPanelWorker` : un autre mod ajoute un onglet par défs, sans patch. Prévu pour accueillir RimPacts (voir `VFEClassical_ThroughTheAges\DESIGN.md`).

## 2. Architecture proposée

Un seul mod, `dibolic.VFEClassical.RimPactsIntegration`, avec trois modules activés par niveau livré :
- dépendances : Harmony, VFE Classical, RimPacts ; `loadAfter` des trois ;
- le Lectern est **facultatif** (onglet du niveau 2 en `LoadFolders` `IfModActive`) ;
- tous les accès à VFEC et RimPacts passent par **un seul fichier pont** (`VfecBridge.cs`, `RimPactsBridge.cs`), comme pour le Lectern, pour la future adaptation 1.7 ;
- patch minimal, aucun Def vanilla modifié, et `Log.Warning("[VFEClassical_RimPacts] ...")` sans planter si un ancrage manque (règles de `CLAUDE.md`) ;
- 1.6 et 1.7 (04/12/2026 : RimPacts a un dossier 1.7 ; VFEC charge sa DLL 1.6 en 1.7 via son `LoadFolders.xml`).

## 3. Niveau 1 : une vraie alliance (socle)

**But** : la république ralliée apparaît dans RimPacts comme une alliée par traité, avec tout ce que ça implique.

Conception :
1. Postfix sur `WorldComponent_Senators.GainFavorOf` : si `Permanent[faction]` vient de passer à vrai (état avant/après), appeler `FormAllianceByTreaty(faction)`. Rien à faire si RimPacts a déjà l'alliance.
2. Signer ensuite la défense (`SignTreaty` puis `expireTick = -1`, `autoRenew = false`, comme `SignPuppetTreaties`). **Traités retenus (décision du 02/12/2026) : alliance + non-agression + défense, rien d'autre** (ni commerce ni passage).
3. Rattrapage au chargement d'une sauvegarde : si une république déjà `Permanent` n'a pas d'alliance RimPacts (parties commencées avant le mod), la créer une fois. Idempotent.
4. Postfix sur `CanBreakAlliance` (et sur la rupture des pactes signés) : verrouiller, avec un message dédié (clé Keyed), puisque VFEC force de toute façon l'alliance.
5. Confiance : **relevée une seule fois** au ralliement, jusqu'à 60 si elle est en dessous (`OffsetTrust(f, max(0, 60 - confiance actuelle), clé Keyed à nous)`), puis **laissée libre** : RimPacts la fait évoluer normalement (entretien des traités, aide, refus d'appel, etc.). Pas de plancher ni de verrou. À vérifier : qu'une confiance qui retombe sous 60 ne déclenche rien de gênant sur les traités déjà signés.

**Vérifications faites le 02/12/2026 (lecture de `RimPacts.dll`, rien testé en jeu)** :
- `FormAlliance` n'exige pas de goodwill réel : `FormAllianceByTreaty(f)` signe l'alliance (`SetAllyPair` → `SignTreaty`), s'assure de la non-agression (sauf blocage de doctrine, voir ci-dessous) et la rend permanente. `LiftGoodwillForForcedAlliance` ne joue que si le goodwill est ≤ 0 ; ici VFEC renvoie 100.
- Factions « listées » : `IsDiplomacyListed` = non cachée, non vaincue, `humanlikeFaction`, non temporaire, ni proxy du joueur, ni vassale seule, **et pas dans la liste noire des réglages**. Les 3 républiques héritent de `FactionBase` (humanlike) : listées sauf liste noire. Le mod journalise un avertissement (une fois) si ce n'est pas le cas.
- Le verrou de rupture passe par un point unique, `UnionTreatyLockReason(ActiveTreaty)` (public) : appelé par l'interface, `BreakTreaty` (par le joueur) et le refus d'appel d'aide de la défense. Un postfix suffit. `CanBreakAlliance(Faction)` reçoit aussi un postfix.
- Autre chemin de rupture de l'alliance : l'attaque non autorisée d'un allié (`BreakAlliance`), qui passe par `CanBreakAlliance` : couverte par le même postfix.
- Une confiance qui retombe sous 60 ne casse rien : la confiance n'est exigée qu'à la signature d'un traité. Rien ne rompt une alliance par manque de confiance (seul `LapseAllianceIfGoodwillFell` s'applique, avec goodwill ≤ 0, impossible ici puisque VFEC le force à 100).
- `OffsetTrust` multiplie les gains positifs (bonus de cour, réglage de gain) : la confiance est donc **écrite directement** (`TrustRecord.trust` + `AddLog`), comme RimPacts le fait pour son union.
- Les chefs des républiques sont de type `VFEC_RepublicSenator` (`fixedLeaderKinds`) : à garder en tête pour le niveau 2 (chef ≠ les 3 sénateurs de la quête).
- Réserve : la non-agression peut être refusée par une doctrine (`DoctrineSignBlock`, doctrine Médiateur notamment, à confirmer) ; le mod la signe alors directement par `SignTreaty`, qui ne vérifie rien.

**Squelette et code niveau 1 écrits et compilés le 02/12/2026** (`dotnet build -c Release`, 0 avertissement, 0 erreur ; **non testé en jeu**) : `Source\RimPactsIntegrationMod.cs` (3 patchs Harmony posés un par un, avertissement sans plantage si l'ancrage manque), `RimPactsBridge.cs`, `VfecBridge.cs`, composant de rattrapage (tous les 2500 ticks, rien de sauvegardé), `About.xml`, `LoadFolders.xml` (1.6 seulement), Keyed anglais, README, `Deploy-Mod.ps1`. Manque : `Preview.png`, (traduction française faite ensuite, voir l onglet plus bas), tests en jeu.
Livrable : un mod minimal (≈ 1 classe de patchs + 1 pont + Keyed). Test en jeu par l'utilisateur : ralliement d'une république → traité d'alliance visible dans l'onglet Diplomatie, renforts, bloc mondial.

## 4. Niveau 2 : sénateurs ↔ cour de la république (deux sens)

**But** : relier les 3 sénateurs de VFEC aux 3 courtisans de RimPacts (chancelier, maréchal, ministre du commerce). Décision du 02/12/2026 : **les deux sens**, c'est l'objectif d'intégration, sous réserve de contrainte technique (étudiée ci-dessous : aucune contrainte bloquante trouvée).

> **Correction du 02/12/2026** : chaque république a **5 sénateurs** (`numSenators` = 5 dans les trois `FactionDef`), pas 3. Le mapping « sénateur *i* ↔ rôle *i* » ci-dessous est **remplacé** par la conception « patrons dans l'ordre » (choix de l'utilisateur). Les sections suivantes sont gardées comme historique des constats ; la référence est ce bloc.

### Conception retenue : patrons dans l'ordre (codée et compilée le 02/12/2026, non testée en jeu)
Quatre « patrons » par république : chancelier (rôle 0), maréchal (1), ministre du commerce (2) et chef (`leaderFavor`). Code : `Source\CourtLink.cs`.

- **VFEC → RimPacts** : *n* = nombre de sénateurs gagnés. Un patron « vous soutient » (faveur remontée à ≥ 60, seuil des bonus de cour de RimPacts) quand *n* ≥ 1 (chancelier), ≥ 2 (maréchal), ≥ 3 (ministre du commerce), ≥ 5 (chef). Immédiat à chaque `GainFavorOf`, puis recalculé toutes les 2500 ticks. Un sénateur perdu avant le ralliement : le patron qui ne remplit plus son seuil est plafonné à 59 (sa faveur n'est pas effacée), seulement si la faveur avait été relevée par nous (état sauvegardé « plancher à nous »).
- **RimPacts → VFEC** : le patron *courtisé* est le meilleur parmi ceux qui ne vous soutiennent pas encore. Il agit sur le **premier sénateur non gagné** (par ordre VFEC, pion vivant). Paliers, chacun **une seule fois par sénateur** (état sauvegardé, remis à zéro si le sénateur est remplacé) : ≥ 40 → `CanBribe` remis à vrai ; ≥ 60 → `NumBribes` − 1 (global, plancher 0) ; ≥ 80 → ralliement par `GainFavorOf`, et le patron **dépense 40 de faveur** (pas de ralliement en chaîne).
- **Le 5e sénateur reste une action VFEC** (quête ou corruption) : la voie de la cour s'arrête quand 4 sont gagnés, ce qui rend la république permanente par un geste voulu côté VFEC.
- **Garde** : Prefix sur `GainFavorOf` qui ignore l'appel si le sénateur est déjà `Favored` (vaut aussi pour les quêtes encore en cours ; on ne clôt jamais une quête).
- **Sécurités** : pas de ralliement sans carte d'origine du joueur ; un échec journalise `[VFEC RimPacts]` sans planter ; une faction sur la liste noire de RimPacts est ignorée.
- Réserves à vérifier en jeu : (1) un courtisan « marié » (proche du joueur marié dans la faction) est à 100 de faveur chez RimPacts : il rallierait un sénateur à chaque passage tant que sa faveur remonte à ≥ 80 (la dépense de 40 le ramène à 60) ; (2) le seuil de 80 est une constante, pas encore un réglage ; (3) le scan de 2500 ticks fait attendre jusqu'à ~40 s après une action de cour ; (4) l onglet « Diplomatie » du Pupitre est fait (voir ci-dessous).

Correspondance : sénateur *i* ↔ rôle *i* du `CourtRecord` (0 chancelier, 1 maréchal, 2 ministre du commerce). À valider selon ce que représente chaque sénateur dans `senatorPerks[i]` / `senatorResearch[i]` avant de fixer l'ordre.

### Sens VFEC → RimPacts (simple)
- Postfix sur `GainFavorOf` : le sénateur *i* est conquis → faveur du courtisan *i* portée à ≥ 60 (seuil des bonus : chancelier ×1,25 confiance, maréchal ×1,15 renforts, ministre du commerce ±3 % prix). Ralliement complet → faveur du chef (`leaderFavor`) ≥ 60 aussi.
- Sénateur perdu avant ralliement (`Notify_PawnDied`, ou « dead favored » du tick quotidien) → faveur du courtisan rabaissée.
- Accès : `WorldComponent_RimPacts.Instance.GetCourt(faction)` (public), `CourtMember.favor` est un champ public.

### Sens RimPacts → VFEC (faisable, par `GainFavorOf` publique)
Ce que fait VFEC pour gagner la faveur d'un sénateur : une quête générée à la demande (bouton « ReQuest », `SenatorQuests.GenerateQuestFor`, qui finit par `QuestPart_GainFavor` → `GainFavorOf`) ou une corruption en argent (1 000 + coût lié à la richesse × nombre de corruptions ; un refus met `CanBribe = false` définitivement). Le code de la corruption est dans des lambdas de `Dialog_SenatorInfo` : à ne pas patcher.

Proposition : **la faveur du courtisan *i* ≥ seuil (à fixer, par ex. 80) fait gagner la faveur du sénateur *i* par la voie diplomatique**, en appelant directement `WorldComponent_Senators.Instance.GainFavorOf(senateur, faction)` (publique, c'est ce que fait la quête). Les actions de cour de RimPacts (envoyé, cadeau, corruption, mariage) deviennent alors une 3e voie vers le ralliement, à côté de la quête et de la corruption VFEC.
Décision du 02/12/2026 : **déclenchement direct** (la variante « faciliter seulement » est écartée). Seuil à fixer, proposition 80, à régler en réglage du mod si possible.

**Paliers de faveur (décision du 02/12/2026, remplace l'idée de simple facilitation)** : la faveur du courtisan *i* agit par paliers sur le sénateur *i* ; la `ReQuest` de VFEC n'est **pas touchée**.
- Palier intermédiaire (**40**, validé le 02/12/2026) : `CanBribe` du sénateur est remis à vrai s'il avait été coupé par un refus (`SenatorInfo.CanBribe`, champ public).
- Palier suivant (**60**, validé le 02/12/2026) : une seule fois par sénateur, `WorldComponent_Senators.NumBribes` est diminué de 1 (plancher 0) : le prix de la corruption baisse d'un cran dans l'échelle de VFEC (`1000 + 0,025 × NumBribes × richesse`). Attention : `NumBribes` est global, le cran profite à tous les sénateurs.
- Palier final (80, réglable) : déclenchement direct du ralliement par `GainFavorOf`.
- Chaque palier n'est accordé qu'**une fois** : prévoir un petit état sauvegardé à nous (`GameComponent`) pour savoir quels paliers ont déjà été payés, sinon une faveur qui oscille remonterait le compteur à chaque passage.

**Deux voies sur le même sénateur (quête en cours + faveur de cour)** : VFEC empêche deux quêtes simultanées pour un sénateur (le bouton `ReQuest` disparaît tant que `info.Quest` est en cours ou non acceptée), mais `GainFavorOf` **n'a aucune garde** : elle remet `Favored = true`, rajoute le perk, et, si les trois sont favorables, redonne +1000 de goodwill, le perk final et la lettre d'unification, puis refait `SetFaction` et `EdgeWalkIn` sur un pion déjà arrivé. Avec notre déclenchement, le cas devient possible : la faveur de cour rallie le sénateur, puis la quête en cours se termine et rappelle `GainFavorOf`.
- Garde obligatoire : Prefix sur `GainFavorOf` qui renvoie faux si `InfoFor(pawn, faction).Favored` est déjà vrai (vaut pour les deux sens) ; les autres récompenses de la quête restent versées, seule la faveur est ignorée.
- Sens inverse (quête terminée d'abord, puis faveur de cour au palier final) : notre déclencheur ne fait rien si `Favored`.
- **Décision du 02/12/2026 : on ne clôt pas la quête en cours.** Seule la garde ci-dessus évite la faveur en doublon ; la quête se termine normalement et verse ses autres récompenses.

Contraintes relevées (aucune bloquante) :
- `GainFavorOf` choisit une carte d'origine au hasard parmi les cartes du joueur (`Find.Maps.Where(IsPlayerHome)`) : **protéger l'appel** quand il n'y en a pas, et quand le sénateur est mort ou absent (`InfoFor` renvoie null).
- Éviter les boucles : VFEC → RimPacts (faveur) puis RimPacts → VFEC (déclenchement) ; un drapeau de réentrance suffit.
- Les sénateurs de VFEC et les courtisans de RimPacts sont deux jeux de pions. Piste à étudier pendant le spike : mettre le sénateur comme `CourtMember.pawn` du rôle *i* (champ modifiable) ; risque : RimPacts régénère les courtisans manquants, et le sénateur change de faction (il rejoint le joueur) à sa conquête. Sinon, garder deux jeux et ne synchroniser que les chiffres (faveur ↔ état `Favored`), ce qui est plus sûr.
- Pas de doublon de récompenses : ne pas redonner les perks/recherches de VFEC par un autre chemin (`GainFavorOf` les donne déjà).

### Onglet Pupitre
`LecternPanelDef` « Diplomatie » : confiance, traités, faveur des 3 courtisans, état des sénateurs, par république (Lectern facultatif, `LoadFolders` `IfModActive`).

## 5. Niveau 3 : union des républiques (ABANDONNÉ le 02/12/2026, étude conservée)

**But initial** : l'unification des trois républiques (lettre « Republics United ») devient un état politique de RimPacts, façon union personnelle.

### Ce que fait l'union de RimPacts (code lu)
- **Un seul emplacement** : `unionFaction` + `unionRuler` + `unionStability` (champs privés). `FormUnion(f, pawn, p)` refuse s'il y en a déjà une autre.
- L'union ne tient que si le **pion souverain** `unionRuler` reste le **chef de la faction** (`f.leader == unionRuler`) ; sinon elle prend fin (`UnionOnLeaderChanged`, `ProcessUnionQuarter`). Le souverain est un proche du joueur marié dans la faction.
- À la formation : alliance, goodwill ≥ 80 (écrit directement), confiance ≥ 60, pactes sans expiration, tribut et rivalité annulés, espions rappelés, confiance −5 avec toutes les autres factions, notoriété +10.
- Pendant l'union : la faction **rejoint automatiquement vos guerres** (`UnionJoinPlayerWar`, privée), alliance/non-agression/défense non rompables (`IsUnionAutoPact`).
- Fin : stabilité à 0 (départ 50, +5 par trimestre si confiance ≥ 70, − notoriété/20, −20 si appel refusé), hostilité ou guerre avec la faction, mort ou remplacement du souverain. À la **rupture** : goodwill −40, confiance −20, et le souverain **repasse dans la faction du joueur** puis est ramené en nacelle.

### Verdict par piste
- **3a, détourner `FormUnion` pour une république : déconseillée.**
  - Méthode et champs privés : réflexion/`Traverse`, fragile à chaque mise à jour de RimPacts.
  - Un seul emplacement : 1 république sur 3.
  - Souverain obligatoire : il faudrait prendre le chef de la république, qui se retrouverait kidnappé vers le joueur à la rupture.
  - La rupture (goodwill −40) entre en conflit avec le verrou de VFEC (goodwill forcé à 100).
- **3b, mécanique à nous (« République unie »), avec uniquement ce qui apporte du jeu : recommandée si on veut aller au niveau 3.**
  - Déclencheur : `RepublicDef.United` (les 3 parties ralliées, la lettre « Republics United »).
  - Effet A : les 3 républiques **acceptent toujours l'appel aux armes** : postfix sur `SpyDipAllyCallChance(ally, out trust, out busy)` (publique) → 1,0 pour une république unie ; appel via `SpyDipAllyCallRequest(ally, foe)` (publique).
  - Effet B (optionnel) : elles **rejoignent d'elles-mêmes vos guerres**, comme l'union. Il n'y a pas d'API publique équivalente ; il faudrait déclencher l'appel aux armes automatiquement à la déclaration d'une guerre, ce qui reste à étudier (coût en confiance −8 de l'appel à neutraliser).
  - Effet C : confiance relevée à 70 (seuil de stabilité de l'union) et bonus de cour (§4) étendus aux 3.
  - Pas de jauge de stabilité ni de rupture : VFEC rend déjà la faction permanente, une jauge qui peut casser l'alliance serait contradictoire.
- **3c, s'arrêter au niveau 2 : toujours acceptable.**

Décision du 02/12/2026 : **niveau 3 abandonné** (3c). Étude conservée au cas où l idée reviendrait ; le projet s arrête au niveau 2.

## 6. Étapes de travail

0. ~~Chercher si cette intégration existe déjà~~ : **fait le 02/12/2026, rien trouvé** (voir §9). À refaire rapidement avant publication.
1. Valider les points « à vérifier » du niveau 1 par lecture de `RimPacts.dll`, puis par une courte session de test en jeu (l'utilisateur).
2. Niveau 1 : squelette de mod (modèle `VFEClassical_RepublicLectern`), pont, patchs, Keyed, `About.xml`, README en anglais, compilation. Test utilisateur.
3. Niveau 2 : table de correspondance (valider l'ordre des sénateurs), sens VFEC → RimPacts, puis RimPacts → VFEC, onglet Lectern. Test utilisateur.
4. ~~Niveau 3~~ : abandonné le 02/12/2026 (voir §5, conservé comme étude).
5. `Preview.png`, publication **sur demande uniquement**.

## 7. Décisions pour l'utilisateur

1. ~~Nom du dossier~~ : tranché le 02/12/2026, `RimPacts`.
2. ~~Traités automatiques~~ : tranché le 02/12/2026, alliance + non-agression + défense.
3. ~~Confiance~~ : tranché le 02/12/2026, relevée à 60 une fois au ralliement, puis libre.
4. ~~Niveau 2, sens~~ : tranché le 02/12/2026, **les deux sens** (aucune contrainte bloquante trouvée).
5. ~~Niveau 2, mapping 5 sénateurs/4 patrons~~ : tranché le 02/12/2026, **patrons dans l ordre** (voir §4). ~~Sens RimPacts → VFEC~~ : tranché le 02/12/2026, **paliers** de faveur (CanBribe, puis -1 au compteur de corruptions, puis déclenchement à 80), `ReQuest` intacte, garde contre le double appel de `GainFavorOf` (voir §4). Paliers fixés à 40, 60 et 80. Quête en cours jamais clôturée.
6. ~~Niveau 3~~ : tranché le 02/12/2026, **abandonné** (jugé trop risqué). Le projet s arrête au niveau 2.

## 8. Limites connues

- Rien n'a été exécuté : tout vient de la lecture des DLL décompilées (ILSpy) et des docs de RimPacts. Le test en jeu est fait par l'utilisateur.
- RimPacts change souvent (numéros « sujets à équilibrage ») : les noms de méthodes cités sont ceux de la version du workshop du 02/12/2026.
- Les chaînes de journal de RimPacts sont corrompues à la décompilation (encodage) : sans conséquence pour la logique.

## 9. Recherche d'un mod existant (02/12/2026)

- Workshop local (mods abonnés) : seuls RimPacts lui-même et deux mods qui le citent sans rapport (`wowgag.JoinSocietiesOrders`, `ROBTRG.HotelsAndRecreation`) ; aucun ne mentionne VFE Classical.
- Dans RimPacts : aucune référence à VFEC (DLL, defs, patchs, docs). Sa FAQ annonce seulement une détection automatique de quelques gros mods et une compatibilité élargie « plus tard ».
- Dans VFEC : aucune référence à RimPacts.
- Recherche web (miroirs du Workshop, résultats limités, pas d'accès au Discord) : aucun patch ni mod de compatibilité VFE Classical × RimPacts. **Non concluant pour le Discord et les commentaires Workshop** : à vérifier à la main avant publication (commentaires de RimPacts 3762723122 et de VFE Classical 2787850474).

### Onglet « Diplomatie » du Pupitre (fait le 02/12/2026, compilé, non testé en jeu)
Projet séparé `Source\Lectern\` (DLL `Lectern\1.6\Assemblies\VFEC_RimPactsIntegration_Lectern.dll`, def `Lectern\1.6\Defs\PanelDefs\Panel_Diplomacy.xml`), chargé seulement si le Pupitre est actif (`LoadFolders.xml`, `IfModActive="dibolic.VFEClassical.RepublicLectern"`), pour que le mod fonctionne sans lui. Lecture seule, par république : traités et confiance RimPacts, 4 patrons (barre de faveur, « vous soutient » / « courtisé » / seuil manquant), 5 sénateurs (gagné, corruption possible, prochain sénateur de la cour), palier suivant du patron courtisé.
- Le cœur (`VfecBridge`, `RimPactsBridge`, `CourtLink`) est devenu `public` pour que l'onglet s'appuie dessus ; `CourtLink.TryGetCourtedPatron` est partagé avec la logique.
- La DLL du Pupitre est référencée depuis le build local (`LecternDll` dans le csproj, à régler si le chemin change).
- Textes en anglais et en **français** dans le mod lui-même (`Languages/English` et `Languages/French`, fichier `Keyed/VFEC_RimPactsIntegration.xml`, 23 clés chacun ; décision du 02/12/2026 : le pack de traduction ne couvre que les mods externes). Termes alignés sur la traduction française de RimPacts (chancelier, maréchal, ministre du commerce, chef, corruption, émissaire). Le terme « corruption » pour le pot-de-vin des sénateurs de VFEC est à confirmer quand le Keyed de VFEC sera traduit dans le pack.

### Preview (faite le 02/12/2026)
`About\Preview.png` (630×330) : le sénateur en entier à gauche (art `Textures/UI/HeroArt/NeronNeolithic.png` de VFE Classical, découpe transparente) sur un fond d'espace dessiné par le script, le personnage de la preview de RimPacts à droite (sans sa barre d'interface), coupure oblique, titre « VFE Classical × RimPacts » et sous-titre « Senators and diplomacy ». Générée par `New-Preview.ps1` (lit l'art de VFEC et la preview de RimPacts en lecture seule, exclu du déploiement comme tous les `.ps1`). Décision du 02/12/2026 : cette preview est retenue pour la publication (elle réutilise les images de VFEC et de RimPacts ; le mod n a de sens qu avec les deux).

### Options du mod (faites le 02/12/2026, compilées, non testées en jeu)
`Source\IntegrationSettings.cs` (`ModSettings` + `Mod`, fenêtre Options > Réglages des mods) : seuils 40 / 60 / 80 (ordre reopen ≤ cheaper ≤ rally imposé), case « la cour peut rallier des sénateurs », faveur dépensée par ralliement (40, 0 = pas de délai), confiance initiale (60, relevée une fois), bouton de remise à zéro. `CourtLink` et `RimPactsBridge` lisent les réglages ; l'onglet Diplomatie affiche donc les seuils choisis. Fixes volontairement : limite de 4 sénateurs (`MaxCourtRallyFrom = 3`) et plancher de faveur 60. Clés `VFECRP_Settings_*` en EN et FR (35 clés par langue).
