// Catalogue des options : uniquement des textes et des bornes. La logique vit dans le mod.
// t: bascule « toggle », curseur « slider », bouton « action », suite de boutons « set ».
// host: réservé à l'hôte en multijoueur. warn: reste enregistré dans la sauvegarde.
window.CATALOG = [
  {
    id: 'player', name: 'Joueur', icon: 'player', lead: 'Survie, santé et déplacements.',
    groups: [
      { name: 'Santé', rows: [
        { id: 'god', t: 'toggle', n: 'Invincible', d: 'Plus aucun dégât.', k: 'dieu god mode vie' },
        { id: 'heal', t: 'action', n: 'Tout remettre à neuf', d: 'Vie, faim, soif, sommeil, énergie.', b: 'Soigner', k: 'heal soin' },
        { id: 'armor', t: 'toggle', n: 'Armure inusable', d: 'Les pièces portées ne cassent plus.' },
        { id: 'nofall', t: 'toggle', n: 'Pas de dégâts de chute', k: 'fall' },
        { id: 'noKnockdown', t: 'toggle', n: 'Inébranlable', d: 'Aucun coup ne te jette au sol.', k: 'knockdown stun' },
        { id: 'nofire', t: 'toggle', n: 'Ignifugé', d: 'Les flammes s’éteignent aussitôt.', k: 'feu' },
        { id: 'healthy', t: 'toggle', n: 'Jamais malade' },
        { id: 'noblood', t: 'toggle', n: 'Toujours propre', d: 'Le sang disparaît tout seul.' },
        { id: 'clean', t: 'action', n: 'Se laver', d: 'Sang, boue et odeur de mouffette.', b: 'Laver' }
      ] },
      { name: 'Besoins', rows: [
        { id: 'stamina', t: 'toggle', n: 'Endurance infinie', k: 'energie stamina' },
        { id: 'hunger', t: 'toggle', n: 'Jamais faim', k: 'nourriture' },
        { id: 'thirst', t: 'toggle', n: 'Jamais soif', k: 'eau' },
        { id: 'rest', t: 'toggle', n: 'Jamais fatigué', k: 'sommeil dormir' },
        { id: 'warm', t: 'toggle', n: 'Toujours au chaud', d: 'Ni froid, ni vêtements mouillés.', k: 'temperature' },
        { id: 'breath', t: 'toggle', n: 'Apnée illimitée', k: 'oxygene respirer eau noyade' },
        { id: 'sleepReset', t: 'action', n: 'Dormir à nouveau', d: 'Annule le délai avant de redormir.', b: 'Autoriser' },
        { id: 'strength', t: 'set', n: 'Niveau de force', arg: 'level', opts: [[1, '1'], [25, '25'], [50, '50'], [100, '100']] }
      ] },
      { name: 'Déplacement', rows: [
        { id: 'speed', t: 'slider', n: 'Vitesse', min: 0.5, max: 8, step: 0.1, def: 1, u: '×', k: 'courir marcher' },
        { id: 'jump', t: 'slider', n: 'Hauteur de saut', min: 0.5, max: 12, step: 0.1, def: 1, u: '×' },
        { id: 'swim', t: 'slider', n: 'Vitesse de nage', min: 0.5, max: 10, step: 0.1, def: 1, u: '×' },
        { id: 'gravity', t: 'slider', n: 'Gravité', min: 0.1, max: 2, step: 0.05, def: 1, u: '×' },
        { id: 'infiniteJump', t: 'toggle', n: 'Sauts à l’infini', d: 'Saute de nouveau en plein air.' },
        { id: 'fly', t: 'toggle', n: 'Voler à travers tout', d: 'WASD, Espace monte, Ctrl descend, Maj accélère.', k: 'noclip vol' },
        { id: 'flySpeed', t: 'slider', n: 'Vitesse de vol', min: 2, max: 80, step: 1, def: 12, u: ' m/s', quiet: true },
        { id: 'ghost', t: 'toggle', n: 'Fantôme', d: 'Les créatures ne te voient plus.', k: 'invisible furtif' }
      ] },
      { name: 'Mort', rows: [
        { id: 'noFinalDeath', t: 'toggle', n: 'Jamais de fin de partie', d: 'Tu te relèves à chaque fois.', k: 'game over' },
        { id: 'respawnHere', t: 'toggle', n: 'Réapparaître sur place' },
        { id: 'keepItems', t: 'toggle', n: 'Garder ses objets', d: 'Ton sac te suit après la mort.' },
        { id: 'revive', t: 'action', n: 'Me relever', d: 'Quand tu es à terre.', b: 'Relever' },
        { id: 'suicide', t: 'action', n: 'Mourir', d: 'Pour te débloquer.', b: 'Mourir', danger: true, ask: 'Ton personnage va mourir. Continuer ?' }
      ] }
    ]
  },
  {
    id: 'weapons', name: 'Armes', icon: 'weapons', lead: 'Dégâts, munitions et abattage.',
    groups: [
      { name: 'Tir', rows: [
        { id: 'ammo', t: 'toggle', n: 'Munitions infinies', d: 'Le chargeur reste plein.', k: 'ammo recharge' },
        { id: 'rapid', t: 'toggle', n: 'Tir rapide', k: 'cadence' },
        { id: 'tight', t: 'toggle', n: 'Tir groupé', d: 'Le fusil à pompe ne disperse plus.', k: 'precision' },
        { id: 'gun', t: 'slider', n: 'Dégâts des projectiles', min: 1, max: 50, step: 0.5, def: 1, u: '×' },
        { id: 'bulletSpeed', t: 'slider', n: 'Vitesse des projectiles', d: 'Balles, flèches et carreaux.', min: 0.5, max: 5, step: 0.1, def: 1, u: '×' },
        { id: 'blast', t: 'slider', n: 'Dégâts d’explosion', min: 1, max: 30, step: 0.5, def: 1, u: '×' },
        { id: 'trails', t: 'toggle', n: 'Voir les trajectoires' }
      ] },
      { name: 'Corps à corps', rows: [
        { id: 'melee', t: 'slider', n: 'Dégâts de mêlée', min: 1, max: 50, step: 0.5, def: 1, u: '×' },
        { id: 'swing', t: 'slider', n: 'Vitesse de frappe', min: 0.5, max: 4, step: 0.1, def: 1, u: '×' },
        { id: 'freeSwing', t: 'toggle', n: 'Frapper sans effort', d: 'Aucun coût d’endurance.' },
        { id: 'dismember', t: 'toggle', n: 'Démembrement assuré' },
        { id: 'block', t: 'toggle', n: 'Parade parfaite', d: 'Bloquer annule tous les dégâts.' }
      ] },
      { name: 'Équipement', rows: [
        { id: 'oneHitKill', t: 'toggle', n: 'Un coup tue', d: 'Toute créature blessée meurt.', host: true, k: 'one hit' },
        { id: 'oneHitTree', t: 'toggle', n: 'Un coup par arbre', k: 'couper bois hache' },
        { id: 'batteries', t: 'toggle', n: 'Batteries infinies', d: 'Lampe, tronçonneuse, vision nocturne, taser.', k: 'pile' }
      ] }
    ]
  },
  {
    id: 'items', name: 'Objets', icon: 'items', custom: true, lead: 'Tout l’inventaire du jeu.',
    groups: [
      { name: 'Inventaire', rows: [
        { id: 'stack', t: 'slider', n: 'Capacité d’empilement', d: 'Porte plus de chaque objet.', min: 1, max: 50, step: 1, def: 1, u: '×', k: 'stack' },
        { id: 'infFood', t: 'toggle', n: 'Consommables infinis', d: 'Mangé ou bu, aussitôt rendu.', k: 'nourriture medicament' }
      ] },
      { name: 'Ramassage', rows: [
        { id: 'magnet', t: 'toggle', n: 'Aimant à objets', d: 'Ramasse tout ce que tu frôles.', k: 'loot auto' },
        { id: 'magnetRadius', t: 'slider', n: 'Portée de l’aimant', min: 1, max: 15, step: 0.5, def: 4, u: ' m', quiet: true },
        { id: 'items.collect', t: 'set', n: 'Ramasser autour', arg: 'radius', opts: [[5, '5 m'], [15, '15 m'], [30, '30 m']], k: 'loot' }
      ] },
      { name: 'Fabrication', rows: [
        { id: 'craftSpeed', t: 'slider', n: 'Vitesse de fabrication', min: 1, max: 20, step: 0.5, def: 1, u: '×', k: 'craft' },
        { id: 'freeCraft', t: 'toggle', n: 'Fabrication gratuite', d: 'Les ingrédients restent sur le tapis.', k: 'craft' }
      ] }
    ]
  },
  {
    id: 'build', name: 'Construction', icon: 'build', lead: 'Bâtis sans compter.',
    groups: [
      { name: 'Matériaux', rows: [
        { id: 'infLogs', t: 'toggle', n: 'Bûches et pierres infinies', d: 'Ce que tu portes ne s’épuise pas.', k: 'loghack rondins' },
        { id: 'infMaterials', t: 'toggle', n: 'Plans gratuits', d: 'Les plans n’utilisent plus tes objets.' },
        { id: 'fullLoad', t: 'toggle', n: 'Poser toute la charge', d: 'Pose d’un coup tout ce que tu portes.' },
        { id: 'noCuttings', t: 'toggle', n: 'Sans chutes de bois' }
      ] },
      { name: 'Chantier', rows: [
        { id: 'instantBuild', t: 'toggle', n: 'Construction instantanée', d: 'Un plan posé est déjà fini.' },
        { id: 'skipAnims', t: 'toggle', n: 'Sans animation', d: 'Pose immédiate des éléments.' },
        { id: 'finishBlueprints', t: 'set', n: 'Finir les plans autour', arg: 'radius', opts: [[25, '25 m'], [100, '100 m'], [5000, 'Tous']], host: true },
        { id: 'cancelBlueprints', t: 'set', n: 'Annuler les plans autour', arg: 'radius', opts: [[25, '25 m'], [100, '100 m'], [5000, 'Tous']], danger: true },
        { id: 'solidBuild', t: 'toggle', n: 'Structures indestructibles', host: true, k: 'degats' },
        { id: 'repair', t: 'set', n: 'Réparer autour', arg: 'radius', opts: [[15, '15 m'], [60, '60 m'], [200, '200 m']], host: true },
        { id: 'buildCaves', t: 'toggle', n: 'Construire dans les grottes' },
        { id: 'creative', t: 'toggle', n: 'Mode créatif', d: 'Réglage officiel du jeu.', host: true, warn: true }
      ] },
      { name: 'Campement', rows: [
        { id: 'fires', t: 'toggle', n: 'Feux éternels', d: 'Les feux allumés ne meurent plus.', host: true },
        { id: 'fastCook', t: 'toggle', n: 'Cuisson instantanée', d: 'Cuit d’un coup, ne brûle pas.', host: true },
        { id: 'fastDry', t: 'toggle', n: 'Séchage instantané', host: true, k: 'viande sechoir' },
        { id: 'water', t: 'toggle', n: 'Collecteurs toujours pleins', host: true, k: 'eau pluie' },
        { id: 'fastGrow', t: 'toggle', n: 'Pousse instantanée', d: 'Les potagers mûrissent aussitôt.', host: true, k: 'plante jardin' }
      ] }
    ]
  },
  { id: 'world', name: 'Monde', icon: 'world', custom: true, lead: 'Heure, saisons, météo et nature.',
    groups: [
      { name: 'Temps', rows: [
        { id: 'lockTime', t: 'toggle', n: 'Figer l’heure', host: true },
        { id: 'timeSpeed', t: 'slider', n: 'Cours du temps', d: 'Plus haut : les jours passent plus vite.', min: 0.1, max: 20, step: 0.1, def: 1, u: '×', host: true },
        { id: 'gameSpeed', t: 'slider', n: 'Vitesse du jeu', d: 'Ralenti ou accéléré.', min: 0.1, max: 4, step: 0.05, def: 1, u: '×' },
        { id: 'lockSeason', t: 'toggle', n: 'Bloquer la saison', host: true },
        { id: 'noRain', t: 'toggle', n: 'Jamais de pluie', host: true },
        { id: 'wind', t: 'slider', n: 'Vent', d: 'À gauche : naturel.', min: -0.05, max: 1, step: 0.05, def: -0.05, u: '', auto: -0.01, pct: true }
      ] },
      { name: 'Nature', rows: [
        { id: 'trees.regrow', t: 'action', n: 'Faire repousser les arbres', b: 'Repousser', host: true },
        { id: 'trees.cut', t: 'set', n: 'Couper les arbres autour', arg: 'radius', opts: [[10, '10 m'], [25, '25 m'], [60, '60 m']], host: true },
        { id: 'bushes.clear', t: 'set', n: 'Raser les buissons', arg: 'radius', opts: [[10, '10 m'], [25, '25 m'], [60, '60 m']] },
        { id: 'noGrass', t: 'toggle', n: 'Masquer l’herbe', k: 'grass fps' }
      ] },
      { name: 'Objets du monde', rows: [
        { id: 'items.refill', t: 'action', n: 'Remplir les contenants', d: 'Caisses et valises déjà fouillées.', b: 'Remplir', host: true, k: 'loot coffre' },
        { id: 'objects.break', t: 'set', n: 'Briser caisses et objets', arg: 'radius', opts: [[10, '10 m'], [25, '25 m']] },
        { id: 'doors.open', t: 'set', n: 'Ouvrir les portes', arg: 'radius', opts: [[10, '10 m'], [30, '30 m']] },
        { id: 'pickups.clear', t: 'set', n: 'Effacer les objets au sol', arg: 'radius', opts: [[5, '5 m'], [15, '15 m']], danger: true }
      ] }
    ]
  },
  {
    id: 'ai', name: 'Créatures', icon: 'ai', lead: 'Cannibales, mutants et animaux.', extra: true,
    groups: [
      { name: 'Comportement', rows: [
        { id: 'aiFreeze', t: 'toggle', n: 'Figer toutes les créatures', host: true },
        { id: 'noAnimals', t: 'toggle', n: 'Sans animaux', host: true },
        { id: 'aiSpeed', t: 'slider', n: 'Vitesse des créatures', min: 0.1, max: 3, step: 0.05, def: 1, u: '×' },
        { id: 'aiAnger', t: 'slider', n: 'Colère des cannibales', d: 'À gauche : naturelle.', min: 0, max: 1, step: 0.05, def: 0, u: '', auto: 0, pct: true, host: true },
        { id: 'aiArmor', t: 'slider', n: 'Armure des cannibales', d: 'À gauche : naturelle.', min: 0, max: 1, step: 0.05, def: 0, u: '', auto: 0, pct: true, host: true },
        { id: 'enemyGod', t: 'toggle', n: 'Ennemis invincibles', d: 'Pour s’entraîner.' }
      ] },
      { name: 'Élimination', rows: [
        { id: 'aura', t: 'toggle', n: 'Zone mortelle', d: 'Les ennemis proches meurent.', host: true, k: 'kill aura' },
        { id: 'auraRadius', t: 'slider', n: 'Rayon de la zone', min: 3, max: 60, step: 1, def: 15, u: ' m', quiet: true },
        { id: 'ai.kill', t: 'set', n: 'Tuer les ennemis autour', arg: 'radius', opts: [[20, '20 m'], [60, '60 m'], [200, '200 m']], host: true },
        { id: 'ai.burn', t: 'set', n: 'Enflammer autour', arg: 'radius', opts: [[15, '15 m'], [40, '40 m']], host: true },
        { id: 'ai.shock', t: 'set', n: 'Électrocuter autour', arg: 'radius', opts: [[15, '15 m'], [40, '40 m']], host: true },
        { id: 'ai.remove', t: 'set', n: 'Retirer du monde', arg: 'kind', opts: [['cannibal', 'Cannibales'], ['creepy', 'Mutants'], ['animal', 'Animaux']], host: true, danger: true },
        { id: 'ai.clearDead', t: 'action', n: 'Retirer les cadavres', b: 'Nettoyer', host: true }
      ] },
      { name: 'Attaques', rows: [
        { id: 'event.retreat', t: 'action', n: 'Faire fuir les attaquants', b: 'Repousser', host: true },
        { id: 'event.clear', t: 'action', n: 'Annuler les attaques prévues', b: 'Annuler', host: true },
        { id: 'event.creepy', t: 'action', n: 'Attaque de mutants', b: 'Déclencher', host: true }
      ] }
    ]
  },
  {
    id: 'friends', name: 'Compagnons', icon: 'friends', lead: 'Kelvin et Virginia.',
    groups: [
      { name: 'Kelvin', rows: [
        { id: 'kelvin.here', t: 'action', n: 'Le faire venir', b: 'Appeler', host: true },
        { id: 'kelvin.goto', t: 'action', n: 'Aller le voir', b: 'Y aller' },
        { id: 'kelvin.heal', t: 'action', n: 'Le soigner', d: 'Vie et besoins au maximum.', b: 'Soigner', host: true },
        { id: 'kelvin.revive', t: 'action', n: 'Le ramener à la vie', b: 'Ranimer', host: true },
        { id: 'kelvin.god', t: 'toggle', n: 'Kelvin invincible', host: true },
        { id: 'kelvin.needs', t: 'toggle', n: 'Kelvin infatigable', d: 'Ni faim, ni soif, ni peur.', host: true },
        { id: 'kelvin.spawn', t: 'action', n: 'Un Kelvin de plus', b: 'Créer', host: true, ask: 'Ce Kelvin restera dans ta partie.' }
      ] },
      { name: 'Virginia', rows: [
        { id: 'virginia.here', t: 'action', n: 'La faire venir', b: 'Appeler', host: true },
        { id: 'virginia.goto', t: 'action', n: 'Aller la voir', b: 'Y aller' },
        { id: 'virginia.heal', t: 'action', n: 'La soigner', d: 'Vie et besoins au maximum.', b: 'Soigner', host: true },
        { id: 'virginia.revive', t: 'action', n: 'La ramener à la vie', b: 'Ranimer', host: true },
        { id: 'virginia.god', t: 'toggle', n: 'Virginia invincible', host: true },
        { id: 'virginia.needs', t: 'toggle', n: 'Virginia infatigable', d: 'Ni faim, ni soif, ni peur.', host: true },
        { id: 'virginia.love', t: 'action', n: 'Gagner sa confiance', d: 'Elle devient ton amie.', b: 'Gagner', host: true },
        { id: 'virginia.visit', t: 'action', n: 'Provoquer sa visite', b: 'Inviter', host: true },
        { id: 'virginia.spawn', t: 'action', n: 'Une Virginia de plus', b: 'Créer', host: true, ask: 'Cette Virginia restera dans ta partie.' }
      ] }
    ]
  },
  {
    id: 'vehicles', name: 'Véhicules', icon: 'vehicles', lead: 'Plus vite, plus loin.',
    groups: [
      { name: 'Obtenir', rows: [
        { id: 'items.add', t: 'set', n: 'Dans l’inventaire', arg: 'id', fixed: { n: 1 }, opts: [[626, 'Deltaplane'], [630, 'Roue électrique']] },
        { id: 'prefab.spawn', t: 'set', n: 'Faire apparaître', arg: 'id', opts: [['GolfCart', 'Voiturette'], ['SnowCart', 'Voiturette des neiges'], ['LogSled', 'Traîneau']], host: true },
        { id: 'cart.here', t: 'action', n: 'Amener la voiturette la plus proche', b: 'Amener', host: true }
      ] },
      { name: 'Roue électrique', rows: [
        { id: 'kv.speed', t: 'slider', n: 'Vitesse', min: 1, max: 6, step: 0.1, def: 1, u: '×', k: 'knight v' },
        { id: 'kv.jump', t: 'slider', n: 'Saut', min: 1, max: 6, step: 0.1, def: 1, u: '×', k: 'knight v' },
        { id: 'kv.battery', t: 'toggle', n: 'Batterie infinie', k: 'knight v' },
        { id: 'kv.stable', t: 'toggle', n: 'Jamais de chute', k: 'knight v' }
      ] },
      { name: 'Voiturette', rows: [
        { id: 'cart.speed', t: 'slider', n: 'Puissance', min: 1, max: 6, step: 0.1, def: 1, u: '×', k: 'golf' },
        { id: 'cart.battery', t: 'toggle', n: 'Batterie infinie', k: 'golf' }
      ] },
      { name: 'Deltaplane', rows: [
        { id: 'glider.speed', t: 'slider', n: 'Vitesse', min: 1, max: 6, step: 0.1, def: 1, u: '×' },
        { id: 'glider.lift', t: 'slider', n: 'Portance', min: 1, max: 8, step: 0.1, def: 1, u: '×' }
      ] },
      { name: 'Autres', rows: [
        { id: 'raft.speed', t: 'slider', n: 'Vitesse du radeau', min: 1, max: 10, step: 0.1, def: 1, u: '×' },
        { id: 'sled.speed', t: 'slider', n: 'Vitesse du traîneau', d: 'Même chargé.', min: 1, max: 5, step: 0.1, def: 1, u: '×' },
        { id: 'zip.speed', t: 'slider', n: 'Vitesse des tyroliennes', min: 1, max: 8, step: 0.1, def: 1, u: '×' }
      ] }
    ]
  },
  { id: 'travel', name: 'Voyage', icon: 'travel', custom: true, lead: 'Carte en direct et téléportation.',
    groups: [
      { name: 'Sauts', rows: [
        { id: 'tp.back', t: 'action', n: 'Revenir d’où je viens', b: 'Retour' },
        { id: 'tp.look', t: 'action', n: 'Aller où je regarde', b: 'Aller' },
        { id: 'tp.surface', t: 'action', n: 'Remonter à la surface', b: 'Remonter', k: 'coince unstuck' },
        { id: 'tp.step', t: 'set', n: 'Passer à travers', d: 'Avance dans la direction du regard.', arg: 'd', opts: [[3, '3 m'], [10, '10 m'], [50, '50 m']] }
      ] }
    ] },
  {
    id: 'visual', name: 'Visuel', icon: 'visual', lead: 'Voir plus, voir mieux.',
    groups: [
      { name: 'Vision à travers les murs', rows: [
        { id: 'esp.enemy', t: 'toggle', n: 'Ennemis', k: 'esp wallhack' },
        { id: 'esp.animal', t: 'toggle', n: 'Animaux', k: 'esp' },
        { id: 'esp.friend', t: 'toggle', n: 'Compagnons', k: 'esp' },
        { id: 'esp.item', t: 'toggle', n: 'Objets au sol', d: 'Tous, ou celui choisi dans Objets.', k: 'esp' },
        { id: 'esp.range', t: 'slider', n: 'Portée', min: 20, max: 400, step: 10, def: 150, u: ' m', quiet: true }
      ] },
      { name: 'Image', rows: [
        { id: 'fov', t: 'slider', n: 'Champ de vision', d: 'Ajouté au réglage du jeu.', min: -20, max: 50, step: 1, def: 0, u: '°', k: 'fov' },
        { id: 'lamp', t: 'toggle', n: 'Vision claire', d: 'Éclaire tout, la nuit et dans les grottes.', k: 'fullbright nuit lumiere' },
        { id: 'lampPower', t: 'slider', n: 'Force de l’éclairage', min: 0.1, max: 5, step: 0.1, def: 1, u: '×', quiet: true },
        { id: 'noFog', t: 'toggle', n: 'Sans brouillard' },
        { id: 'freecam', t: 'toggle', n: 'Caméra libre', d: 'Ton personnage reste sur place. WASD pour bouger.' }
      ] },
      { name: 'Affichage', rows: [
        { id: 'crosshair', t: 'toggle', n: 'Viseur au centre', k: 'reticule mire' },
        { id: 'coords', t: 'toggle', n: 'Afficher les coordonnées' },
        { id: 'fps', t: 'toggle', n: 'Afficher les images/s' },
        { id: 'noHud', t: 'toggle', n: 'Masquer le HUD', d: 'Pour les captures.' },
        { id: 'noUi', t: 'toggle', n: 'Masquer toute l’interface' }
      ] }
    ]
  },
  { id: 'console', name: 'Console', icon: 'console', custom: true, lead: 'Toutes les commandes du jeu.' },
  { id: 'library', name: 'Mods et copies', icon: 'library', custom: true, lead: 'Tes mods RedLoader et tes sauvegardes.' },
  { id: 'settings', name: 'Réglages', icon: 'settings', custom: true, lead: 'Touche, apparence et dépannage.' }
];

window.PROFILES = [
  { id: 'p.calm', name: 'Survie tranquille', d: 'Les besoins en pause, le danger reste.', v: { hunger: true, thirst: true, rest: true, warm: true, healthy: true } },
  { id: 'p.build', name: 'Bâtisseur', d: 'Matériaux sans limite, rien ne casse.', v: { god: true, stamina: true, hunger: true, thirst: true, infLogs: true, infMaterials: true, skipAnims: true, solidBuild: true, oneHitTree: true, noCuttings: true, ghost: true } },
  { id: 'p.explore', name: 'Explorateur', d: 'Rapide, sans chute, sans souffle.', v: { god: true, stamina: true, speed: 1.8, jump: 1.6, breath: true, nofall: true, batteries: true, 'esp.friend': true } },
  { id: 'p.fight', name: 'Guerrier', d: 'Frappe plus fort, sans recharger.', v: { stamina: true, ammo: true, armor: true, freeSwing: true, noKnockdown: true, melee: 3, gun: 3, 'esp.enemy': true } }
];

window.ITEM_CATS = [
  ['all', 'Tout'], ['weapon', 'Armes'], ['ammo', 'Munitions'], ['food', 'Nourriture'],
  ['wear', 'Tenues'], ['mat', 'Matériaux'], ['tool', 'Équipement'], ['docs', 'Documents'], ['other', 'Autres']
];

window.KITS = [
  { name: 'Survie', d: 'Nourriture, soins, corde', items: [[437, 6], [455, 3], [439, 10], [441, 10], [438, 6], [403, 10], [415, 20], [419, 10]] },
  { name: 'Outils', d: 'Hache, pelle, pioche, lampe', items: [[356, 1], [485, 1], [663, 1], [394, 1], [422, 1], [471, 1], [413, 1], [412, 1], [444, 1], [522, 1]] },
  { name: 'Armes à feu', d: 'Avec leurs munitions', items: [[355, 1], [386, 1], [358, 1], [361, 1], [353, 1], [362, 200], [364, 100], [363, 100], [387, 100], [369, 50]] },
  { name: 'Archer', d: 'Arcs, arbalète, flèches', items: [[360, 1], [443, 1], [365, 1], [373, 20], [507, 20], [618, 20], [368, 20]] },
  { name: 'Mêlée', d: 'Katana, machette, haches', items: [[367, 1], [359, 1], [356, 1], [431, 1], [396, 1], [474, 5]] },
  { name: 'Explosifs', d: 'Grenades, bombes, molotovs', items: [[381, 5], [417, 3], [388, 6], [420, 3], [440, 10]] },
  { name: 'Armures', d: 'Tech, solafite, os, antique', items: [[554, 10], [727, 10], [494, 10], [572, 1]] },
  { name: 'Accès', d: 'Les trois badges des bunkers', items: [[566, 1], [567, 1], [568, 1]] },
  { name: 'Vêtements chauds', d: 'Hiver, plongée, camouflage', items: [[500, 1], [499, 1], [558, 1], [495, 1]] },
  { name: 'Voyage', d: 'Deltaplane, roue, GPS', items: [[626, 1], [630, 1], [412, 1], [529, 10], [341, 1], [354, 1]] }
];
