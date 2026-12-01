# Fonctionnalité · Scanner de maintenance

Une balise est allumée au fond de la station. Avant de dépenser sa dernière charge, le joueur veut savoir si elle a encore besoin d’énergie. **À toi de transformer le maintien d’Espace en diagnostic à distance.** Le cours 1 sait déjà reconnaître le geste, le cours 2 sait déjà identifier une cible. Assemble ces deux mécanismes pour créer une nouvelle action de gameplay.

## Partir d’une station jouable

Ouvre ta scène de fin de cours 2.

Lance Play, clique dans Game puis presse **F5**. Maintiens **Espace** pendant une seconde et relâche. Tu dois voir les phases de Scan écrites par **StationTrace**. Ton défi est réussi quand ce même geste fournit aussi un diagnostic exploitable par le joueur.

## Le contrat de jeu

- Un maintien validé lit l’état de la **première balise visible au centre de la caméra**, jusqu’à **12 unités**. Un mur ou un autre objet solide devant elle bloque la lecture.
- Une balise intacte donne **« Balise à alimenter »**. Une balise déjà activée donne **« Balise alimentée · aucune charge nécessaire »**.
- Si le rayon atteint autre chose, manque sa cible ou dépasse la portée, le résultat est **« Aucune balise détectée »**.
- Une pression trop courte donne **zéro diagnostic**. Garder Espace enfoncée après la validation donne **un seul diagnostic**. Relâcher puis recommencer doit permettre une nouvelle lecture.
- Scanner fonctionne même avec un chargeur vide. Les charges, la réserve, le compteur de balises et la porte gardent leur état. Le scanner ne doit pas non plus déclencher le son de réussite d’une activation.