'use strict';
// Rebuild the tactical status sheet from the original paths below. From AM-Unity run
// node tools/art/status-atlas.cjs. Only the baked PNG is loaded by the client.
const fs = require('node:fs');
const path = require('node:path');
const hue = {
  blaze: '310d20 96132c ef3421 ff9434 ffe490',
  amber: '311624 9f350c e47711 ffb82b fff59c',
  ochre: '241b25 784221 c58833 f4c655 ffeeba',
  sun: '35203b a34b19 f59e22 ffe24a fffccf',
  rose: '30132d 841f54 e73270 ff7280 ffdda7',
  wild: '28153e 762558 cf419e ff88e7 ffd7f7',
  crystal: '101738 0d3895 126fe2 14c9ff 92f6fe',
  frost: '101934 185781 2ca5d0 54e5fa c2fffb',
  indigo: '111638 36318e 6054ce 86a3ff c2eeff',
  storm: '2c1440 6a22a7 b148ea e699ff fff6d9',
  tides: '081d36 0a5081 007fb2 1ee5e7 b2ffd6',
  mint: '0f222b 006042 0b9c5b 23e999 c0ffae',
  lime: '132523 266035 67ac2c b4f337 f1ffb0',
  silver: '131931 2b4269 58799e 97cbe1 d6f9ff'
};
const art = [];
// White silhouette, negative space, colored facets, accent. All coordinates in a 100-unit tile.
const mark = (id, swatch, main, cuts='', facets='', sparks='') =>
  art.push({ id, palette:hue[swatch].split(' ').map(s=>'#'+s), main, cuts, facets, sparks });
mark('red','blaze',
 'M53 3L72 26 65 45 89 27 84 60 71 81 53 93 68 68 61 55 40 78 43 64Q24 75 42 95Q6 81 12 50L21 31 23 49Q52 25 42 9L54 21Z',
 'M56 21Q65 39 40 53L46 40 29 59 34 44Z M83 45L71 63 72 54Z',
 'M54 93Q38 92 45 78L57 66 56 78 63 73Z M14 60L35 81 20 73Z',
 'M12 15L15 24 22 27 15 29 12 38 10 29 3 27 10 24Z M76 11L86 4 81 18Z M89 68L98 59 94 77 78 85Z');
mark('blue','crystal',
 'M50 4L78 41 50 93 22 41Z M4 30L18 40 40 84 12 65Z M96 30L82 40 60 84 88 65Z',
 'M50 18L69 42 50 77 31 42Z M13 46L29 69 17 61Z M87 46L71 69 83 61Z',
 'M50 22L66 42 50 70 34 42Z M18 71L37 83 41 92Z M82 71L63 83 59 92Z',
 'M50 26L54 39 64 42 54 46 50 61 46 46 36 42 46 39Z M79 4L81 13 90 16 81 18 79 27 77 18 68 16 77 13Z M15 17L23 10 22 22Z');
mark('fountainSpeed159g','mint',
 'M4 39L20 34 12 21 41 33 51 8 62 33 89 22 81 35 96 39 76 44 58 82 50 94 44 59 23 41Z M1 49L26 51 39 75 13 63Z M99 48L76 51 65 76 88 63Z',
 'M51 28L58 45 51 61 42 44Z M16 35L41 39 37 44Z M83 35L60 40 64 44Z',
 'M9 69L34 78 39 89 25 85Z M91 69L66 78 61 89 75 85Z',
 'M53 32L53 46 49 50 47 40Z');
mark('haste','frost','M7 44L36 18 96 11 75 27 46 34 80 31 62 45 34 52 66 48 44 66 28 67 8 89 20 58 39 39Z M50 67L91 46 72 67 32 82Z','M18 44L40 26 69 21 43 30Z','M44 87L90 62 70 84Z');
mark('shield','indigo','M50 3L92 19 86 60 73 79 50 96 27 79 14 60 8 19Z','M50 17L78 28 72 59 50 80 28 59 22 28Z','M50 22L73 31 68 56 50 72Z','M50 26L57 40 67 43 56 47 50 64 45 48 31 42 45 39Z');
mark('guard','silver','M6 71L25 22 36 38 51 8 67 38 79 21 95 71 77 61 78 84 50 94 22 84 23 61Z','M50 27L65 56 50 46 36 56Z M30 65L50 61 71 65 50 72Z','M26 73L50 80 74 73 50 88Z');
mark('sprint23','amber','M4 32L30 19 74 13 56 34 93 22 60 61 26 72 50 47 13 53 34 33Z M6 70L35 63 13 83Z','M28 45L58 28 44 44Z','M29 91L90 41 74 73Z');
mark('coop23','sun','M27 10L56 24 38 32 29 26 11 51 24 62 43 38 60 37 29 80 2 57 4 39Z M73 90L43 76 62 68 71 74 89 49 76 38 57 62 40 63 71 20 98 43 96 61Z','','M50 27L54 46 68 50 53 55 50 73 46 55 32 50 46 45Z');

// Attack, support and operator fallbacks. Resolved sources use the real skill art.
mark('double23','blaze','M4 47L54 7 40 39 14 59Z M34 59L92 7 74 50 20 91 31 67 18 70Z M48 80L95 40 83 74 34 96Z','M44 55L78 26 59 50Z M62 78L84 58 74 74Z','M14 19L28 10 17 37Z M21 69L11 74 0 99Z');
mark('reconstruct23','tides','M10 20L42 6 42 39 10 52Z M54 10L91 27 91 55 54 39Z M13 65L44 52 44 94 13 78Z M55 53L88 66 55 93Z','M22 27L32 23 32 34 22 38Z M67 28L80 34 80 41 67 35Z','M50 30L68 49 50 70 32 49Z','M50 36L54 46 63 50 54 53 50 64 46 54 38 50 46 46Z');
mark('tenacity23','sun','M11 18L31 12 42 33 29 44 31 57 7 54Z M48 14L90 8 75 42 64 33 51 40 36 22Z M22 52L42 63 60 45 71 56 88 41 82 75 49 95 11 71Z','M53 19L76 16 67 25 57 27Z M37 70L53 76 74 59 67 74 50 85Z','M12 74L3 90 31 82Z M85 60L96 53 96 68Z','M47 30L52 42 66 47 51 51 47 63 43 51 30 47 44 42Z');
mark('diffusion23','storm','M6 34L35 10 25 36 16 45Z M2 57L31 46 24 66 38 87 17 78Z M65 9L96 33 83 45 73 35Z M64 87L78 66 69 46 98 57 84 79Z M48 17L67 53 51 97 34 53Z','M50 38L56 54 50 70 44 53Z','M45 4L58 2 50 22Z');
mark('mlynarEmp38','sun','M77 5L98 4 91 22 50 64 33 49Z M7 35L46 52 61 92 42 75 18 95 4 81 25 59Z','M82 12L58 45 42 53Z M17 77L35 62 39 68Z','M69 59L79 43 77 59 96 57 77 68 77 83Z','M25 8L28 22 40 25 28 28 25 42 22 28 8 25 22 22Z');
mark('m3Regen41','mint','M41 11H59V37H86V56H59V82H41V56H14V37H41Z M4 58L28 69 34 87 11 77Z M96 58L72 69 66 87 89 77Z','M34 45H46V25H52V51H34Z','M49 92L31 82 50 87 71 81Z');
mark('bagpipeArmor149y','ochre','M6 12L35 9 47 25 52 7 79 7 97 28 82 72 50 96 15 68Z','M15 24L38 32 43 46 19 37Z M64 19L80 23 68 43 57 48Z M20 46L44 58 49 79 28 65Z M57 60L79 45 68 65 56 77Z','M48 24L58 35 50 53 40 39Z');
mark('harukaSpeed149y','rose','M8 93L20 58 47 34 29 41 55 13 96 4 77 36 58 42 74 43 55 58 30 64 49 68 21 75Z','M24 64L82 16 37 61Z','M48 91L74 61 94 51 77 76Z','M14 10L17 23 29 27 17 30 14 42 11 30 1 27 11 24Z');
// Three world blessings, scanner, and the four boss marks.
mark('ishar','tides','M48 95L31 73 18 38 2 21 31 28 45 48 51 6 59 48 69 29 98 18 81 40 70 74Z','M24 35L40 51 39 60Z M76 35L60 51 61 60Z M50 51L58 67 49 82 42 66Z','M3 46L25 58 33 81 14 69Z M97 46L75 58 67 81 86 69Z');
mark('sui','blaze','M68 5L58 22 90 11 83 27 48 43 70 48 89 36 90 62 72 86 37 96 10 76 9 46 29 24 19 15 43 12 46 25Z','M38 30L24 49 25 64 43 77 69 71 78 53 59 65 34 57Z M51 32L73 23 59 33Z','M48 45L65 51 51 61 36 53Z','M7 23L10 30 18 32 10 35 7 43 5 35 0 32 5 30Z');
mark('sami','mint','M47 25L54 6 60 35 74 27 74 9 81 24 95 10 91 36 67 54 85 50 66 75 50 96 34 75 15 50 33 54 9 36 5 10 19 24 26 9 26 27 40 35Z','M29 56L44 63 47 72Z M71 56L56 63 53 72Z M50 45L60 55 50 66 40 55Z','M48 72L57 74 50 86Z','M50 13L54 32 66 39 54 42 50 55 46 42 34 39 46 33Z');
mark('item_sweep','lime','M4 49L23 20 47 12 41 24 23 33 16 47 42 39 87 4 63 53 50 62 36 54 15 62 31 78 64 80 81 60 82 34 96 43 92 71 68 93 27 91 8 73Z','M49 45L57 42 51 53 44 50Z','M66 61L82 29 75 63 53 76Z');
mark('boss23','sun','M3 19L34 39 50 6 66 39 97 19 84 72 50 84 16 72Z M17 78L50 88 83 78 79 89 50 97 21 89Z','M15 38L39 52 50 30 61 52 85 38 72 62 50 74 28 62Z','M50 36L63 54 50 68 37 54Z','M50 43L54 52 62 55 53 58 50 65 47 58 39 55 47 52Z');
mark('bossIshar','crystal','M3 15L29 21 38 35 44 19 50 4 57 19 62 35 72 21 97 15 80 54 69 48 61 65 81 62 50 96 20 62 40 65 31 48 20 54Z','M15 24L35 36 25 43Z M85 24L65 36 75 43Z M50 23L61 42 50 64 39 42Z','M10 49L24 61 31 79 10 67Z M90 49L76 61 69 79 90 67Z','M50 32L54 46 50 53 46 46Z');
mark('bossSui','amber','M8 11L28 18 50 5 73 19 93 10 83 46 68 37 77 61 94 45 83 79 65 92 49 76 32 92 16 79 5 45 23 61 32 37 16 46Z','M25 25L44 31 41 43Z M75 25L56 31 59 43Z M34 45L49 54 66 45 59 62 50 66 38 61Z','M51 12L57 29 50 47 43 29Z M26 68L43 72 33 81Z M74 68L57 72 67 81Z');
mark('bossSami','lime','M1 11L20 27 30 4 41 31 27 43 44 49 50 25 56 49 73 43 59 31 70 4 80 27 99 11 88 44 72 55 79 69 50 96 21 69 28 55 12 44Z','M30 63L42 68 49 84Z M70 63L58 68 51 84Z','M50 47L62 58 50 73 38 58Z','M50 4L54 17 65 20 54 22 50 35 46 22 35 20 46 17Z');

// Elemental dragon stacks use five different silhouettes, including in monochrome.
mark('fire','blaze','M47 4L63 13 65 29 88 17 80 42 92 57 77 84 53 96 64 72 60 57 50 73 38 46 30 67 43 92 14 73 6 36 31 48 18 14 46 29Z','M54 25L48 50 34 26 44 32Z M78 40L67 59 66 45Z','M41 64L51 78 57 69 58 82 49 95 40 87Z');
mark('electric','storm','M13 6L43 20 39 33 26 33 36 44 23 58 5 35Z M84 6L54 39 92 28 29 97 42 57 22 70 56 4Z M85 47L95 40 81 78 53 86Z','M62 17L45 47 69 41 48 67 56 50 35 58Z','M37 75L16 96 14 67Z');
mark('earth','ochre','M6 37L25 9 44 29 51 4 75 32 91 16 98 55 75 64 50 41 27 66 7 56Z M16 72L49 53 84 74 50 96Z','M13 36L26 24 36 39 26 36 16 47Z M33 73L50 67 68 74 50 84Z','M44 33L51 15 65 38 50 32Z M68 41L89 28 79 53Z');
mark('ice','frost','M50 2L65 19 58 33 82 20 78 38 97 42 74 53 95 68 76 69 69 82 56 69 50 98 44 69 31 82 24 69 5 68 26 53 3 42 22 38 18 20 42 33 35 19Z','M23 45L40 49 50 28 60 49 77 45 58 58 50 78 43 58Z','M50 36L58 53 50 64 42 53Z');
mark('water','tides','M49 3Q53 21 74 37Q97 54 84 76Q69 97 40 92L24 79Q62 86 71 61Q49 73 34 64Q13 53 49 3Z M6 42Q11 62 25 64L52 74Q7 88 6 42Z','M48 26Q48 40 65 48Q56 59 38 53Z','M65 7L92 29 89 46 81 32Z','M49 32L52 42 60 45 52 48 49 56 46 48 38 45 46 42Z');
mark('stasis','sun','M12 8H88L69 24 68 40 58 50 68 60 69 76 88 92H12L31 76 32 60 42 50 32 40 31 24Z M5 26L21 38 29 68 8 54Z M95 26L79 38 71 68 92 54Z','M27 16H73L50 45Z M27 84L50 55 73 84Z','M31 76L50 63 69 76Z M40 27H60L50 39Z');
// Source-specific fallbacks for historic matches without item identity.
mark('item_shield','sun','M4 28L26 9 74 9 96 28 86 68 50 95 14 68Z','M20 34L35 21H65L80 34 72 61 50 80 28 61Z','M50 25L71 36 66 55 50 72 34 55 29 36Z','M50 26L57 43 70 48 56 53 50 72 44 53 30 48 43 43Z');
mark('item_magicShield','storm','M7 17L50 5 94 17 89 56 66 82 74 36 50 20 26 36 34 82 11 56Z M50 31L67 52 50 95 33 52Z','M51 43L57 55 50 73 44 55Z','M24 11L3 3 4 18Z M76 11L97 3 96 18Z');
mark('item_potion','mint','M42 6H69V16L62 21 68 38 85 52 82 76 66 92 33 93 15 75 17 50 38 33 37 20 30 17 30 6Z','M44 25H55L56 43 74 56 66 79H34L25 57 44 42Z','M28 60L69 52 64 74 37 76Z','M44 43H56V54H68V64H56V75H44V64H32V54H44Z');
mark('item_ironElixir','silver','M15 16L30 5H70L85 16 73 34 94 49 85 68 50 96 15 68 6 49 27 34Z','M25 15H75L64 26H36Z M17 48L39 39 34 60 50 80 66 60 61 39 83 48 76 65 50 87 24 65Z','M50 28L60 46 50 70 40 46Z');
mark('item_artsElixir','storm','M31 4H70L58 27 76 40 77 54 94 63 51 97 6 63 24 53 24 40 42 27Z','M21 62L45 39 37 65 50 84Z M79 62L55 39 63 65 50 84Z','M45 14H55L50 26Z M51 34L58 60 50 76 42 60Z','M80 4L83 17 94 21 83 24 80 37 77 24 66 21 77 17Z');
mark('item_wrathElixir','blaze','M19 12H78L69 32 81 42 75 60 49 93 25 66 9 31 33 49Z M81 33L96 19 92 54 71 80Z','M31 20H64L60 32H44L57 50 60 41 69 52 49 78 40 50 47 52Z','M48 68L57 56 52 71Z M17 77L40 94 14 90Z');
mark('item_move','sun','M5 44L25 21H91L73 37 44 42 73 43 56 60 25 61 40 44Z M4 70L50 68 26 85 8 84Z','M23 33L41 28H68L38 34Z','M98 12L89 48 54 90 69 63 40 89Z');
mark('item_flatMove','frost','M8 38L38 17 90 7 78 45 55 61 37 61 20 76 3 74 20 53 49 39 21 44Z M10 83H66L43 96H13Z','M34 31L78 16 57 34 58 27Z','M48 75L77 53 93 22 86 64 69 75Z');
mark('item_force','lime','M42 92L35 65 5 46 29 47 12 15 40 27 50 3 61 27 91 15 71 47 96 46 64 68 58 92Z','M29 31L44 43 50 28 55 44 70 30 50 63Z M36 59L50 68 48 82Z','M36 76L8 64 17 84 39 91Z M64 76L94 64 83 84 61 91Z');
mark('item_guinsoo','rose','M8 84L30 60 24 50 44 52 78 10 94 3 85 34 51 64 50 82 39 74 23 95Z M6 27L17 10 39 36 34 44Z M64 66L79 56 96 85 81 92Z','M41 57L83 18 59 51Z M18 84L33 68 34 75Z','M36 11L58 12 53 25 33 44 43 24Z');
mark('item_ardent','amber','M12 60L34 28 31 9 50 24 54 14 60 36 85 13 78 48 96 39 76 82 50 94 24 86 3 40Z','M23 56L42 65 52 41 60 61 80 51 69 73 47 87 29 74Z','M34 62L49 67 63 56 50 79Z','M48 49L51 63 64 66 51 70 48 83 45 70 34 66 45 63Z');
mark('item_pipesAura','mint','M15 42L39 19 68 7 69 74 51 92 25 84 25 65 52 56 53 35 22 55Z M75 29L89 14 90 64 75 73Z','M39 71L56 67 49 78Z','M6 15L35 6 19 25 8 44Z M80 89L92 67 90 86Z');
mark('item_hexplate','indigo','M11 28L49 7 88 25 91 68 51 95 12 72Z','M20 36L46 19 35 45 23 47 37 64 28 70Z M80 35L61 24 67 44 76 43 52 80 78 64Z','M56 16L28 55 49 51 39 81 74 39 54 42Z');
mark('item_yuntal','lime','M5 62L42 28 17 22 55 17 96 5 81 46 82 71 70 46 38 86 26 74 66 35 31 53Z M4 83L40 55 17 92Z','M74 24L84 17 77 27Z','M41 93L88 51 69 85Z');
mark('item_fiend','blaze','M9 12L34 25 31 58 43 91 17 69Z M41 4L64 23 52 53 53 92 36 62Z M75 14L93 23 75 65 57 84 65 50Z','M18 24L23 47 25 32Z M47 19L48 35 55 23Z','M10 71L5 90 31 86Z M61 92L84 67 95 68 84 86Z');
mark('item_hunger','rose','M53 6C57 30 82 34 82 59L92 41Q97 78 49 97Q15 90 8 53L26 62Q25 42 49 26Z','M51 27Q37 54 42 63L51 77 64 52 61 67 71 57 65 77 50 86 35 77 30 61Z','M52 45Q39 57 52 69L59 56Z');
mark('item_maw','wild','M5 23L42 34 50 16 59 34 95 23 86 64 58 48 50 71 42 48 14 64Z M13 75L36 62 50 81 64 62 88 75 52 97Z','M14 31L38 41 23 47Z M86 31L62 41 77 47Z','M50 32L56 40 50 52 44 40Z');
mark('item_terminus','indigo','M4 49L43 6 39 30 62 44 43 56 22 44 29 69Z M96 51L57 94 61 70 38 56 57 44 78 56 71 31Z','M31 36L38 40 30 45Z M69 64L62 60 70 55Z','M53 3L87 29 80 44 71 33 49 30Z M47 97L13 71 20 56 29 67 51 70Z','M50 28L55 46 72 50 55 54 50 72 45 54 28 50 45 46Z');
mark('item_protoplasm','mint','M50 4L67 30 57 44 42 45 32 30Z M23 35L39 51 37 68 20 74 3 53Z M77 35L97 53 80 74 63 68 61 51Z M47 63L56 64 69 80 50 96 32 80Z','M50 17L57 31 49 35 43 30Z M25 49L28 62 15 54Z M75 49L85 54 72 62Z','M50 38L64 53 50 66 36 53Z');
mark('item_optics','amber','M5 52L25 19 72 11 96 48 75 80 40 89 20 79Z','M19 53Q46 12 82 48L58 70 37 73Z','M34 46L50 30 69 46 54 67 40 61Z','M54 5L58 43 96 47 58 52 49 96 46 53 4 48 47 44Z');
mark('item_actualize','tides','M62 6L59 36 89 25 63 65 48 71 35 93 40 56 11 68 38 23Z M5 42L33 12 17 51Z M71 75L93 48 83 83 63 92Z','M51 23L45 47 66 43 47 65 51 51 30 54Z','M12 74L30 62 25 90Z M69 10L93 4 66 25Z');
mark('item_celestial','sun','M5 21L28 33 46 29 50 7 54 29 73 33 96 21 79 67 50 95 19 62Z','M21 41L39 45 50 35 62 45 81 41 68 61 50 81 32 61Z','M50 28L58 51 71 55 55 62 50 75 45 62 29 55 42 51Z','M50 16L53 52 71 55 53 58 50 72 47 58 29 55 47 52Z');
mark('item_dream','storm','M13 17L37 25 55 4Q37 59 94 52L73 72 83 92 49 82 22 92 27 71 3 58 22 43Z','M21 57L35 46 43 58 63 68 43 72Z','M58 8L68 26 91 27 75 44 55 36Z','M75 10L79 25 95 29 79 32 75 48 71 32 55 29 71 25Z');
mark('item_shojin','lime','M6 80L29 51 44 46 72 9 96 5 85 28 57 54 53 70 18 95Z M14 16L41 23 31 38 12 52Z','M21 79L78 22 41 72Z','M88 45L86 74 58 92Z M9 65L18 34 28 45Z');
mark('item_zeke','crystal','M4 45L35 22 45 5 52 22 86 17 66 31 39 40 21 61Z M34 58L51 35 69 54 49 75Z M26 82L60 74 80 53 99 60 67 80 55 96 46 83Z','M49 46L56 54 49 65 43 55Z','M10 61L33 74 18 91Z M72 32L94 24 83 52Z');
mark('item_titanic','ochre','M7 54L25 23 44 14 54 29 67 6 96 20 80 73 59 57 57 39 30 93 13 85 38 49Z','M69 19L83 27 75 50 64 35Z M23 40L34 27 39 35Z','M48 86L56 64 67 83 86 82 62 95Z');
mark('item_hurtRegen','mint','M47 94L9 62 6 30 27 12 48 22 70 10 94 31 90 61Z','M29 21L47 33 58 25 46 46 56 55 42 81 44 59 34 55 37 38Z','M55 55H67V44H76V55H87V64H76V75H67V64H55Z');
mark('item_hubris','blaze','M9 9L29 25 50 9 71 25 91 9 85 45 69 66 50 94 30 67 15 46Z','M20 32L40 41 47 61 27 49Z M80 32L60 41 53 61 73 49Z M50 62L59 67 50 81 41 67Z','M51 15L59 30 50 47 41 30Z M8 55L32 77 15 78Z M93 55L68 77 85 78Z');
mark('item_water','tides','M52 4L74 34 58 33 51 26 33 55 45 64 75 48 96 48 72 63 57 77 35 78 15 66 16 41 30 30Z M8 68L28 83 60 83 79 67 95 66 74 91 31 96 13 85Z','M29 46L22 60 23 46Z','M50 36L61 48 48 58 42 53Z');
// Unrecognized general / operator / equipment sources and two tactical reserves.
mark('unknown','silver','M9 23L50 4 91 23 91 73 50 95 9 73Z','M20 31L50 18 80 31 80 65 50 81 20 65Z','M50 26L73 46 50 74 27 46Z','M50 28L55 43 69 46 55 51 50 68 45 51 31 46 45 43Z');
mark('skill','tides','M4 33L32 29 50 4 68 29 96 33 72 55 70 88 50 73 30 88 28 55Z','M49 23L61 41 76 40 59 54 60 67 49 56 39 67 41 54 24 40 39 42Z','M49 29L56 46 49 54 43 46Z');
mark('equipment','sun','M7 28L50 4 93 28 90 71 50 96 10 70Z','M25 29L50 16 75 29 50 43Z M20 39L43 52 43 79 20 63Z M80 39L57 52 57 79 80 63Z','M45 52H55V85H45Z');
mark('slow','storm','M9 12L48 33 89 12 85 34 50 57 15 34Z M9 45L48 69 89 45 85 66 50 94 15 66Z','M23 26L50 39 72 29 49 47Z','M12 86L35 88 5 97Z M89 86L65 88 96 97Z');
mark('stun','sun','M8 35L44 30 53 4 62 28 93 33 69 52 74 82 50 65 28 81 33 50Z M8 71Q38 101 91 60Q65 105 16 90Z','M50 25L57 40 70 41 59 49 61 62 49 55 40 61 42 48 31 41 45 39Z','M16 49L23 58 12 63Z M78 17L93 7 90 20Z');

async function bake(filename, chromium) {
    // Art-directed paths rasterized at 4x, filtered into one non-streaming atlas.
    const browser = await chromium.launch({channel:process.env.ASH_BROWSER||'msedge', headless:true,
        args:['--mute-audio','--disable-background-networking','--disable-gpu']});
    try {
        const page = await browser.newPage();
        const output = await page.evaluate(art => {
            const tile = 128, n = 8;
            const canvas = (w,h) => {
                const image = document.createElement('canvas');
                image.width=w; image.height=h;
                return image.getContext('2d',{alpha:false});
            };
            const atlas=canvas(tile*n,tile*n), ctx=canvas(512,512);
            atlas.imageSmoothingQuality='high';
            ctx.scale(5.12,5.12);
            const gradient=(x,y,X,Y,...colors)=>{
                const g=ctx.createLinearGradient(x,y,X,Y);
                colors.forEach((c,i)=>g.addColorStop(i/(colors.length-1),c));
                return g;
            };
            function layer(d,fill,weight=0,edge='#07101d',a=1) {
                if(!d)return;
                const p=new Path2D(d);
                ctx.globalAlpha=a;
                if(weight){ctx.lineJoin='miter';ctx.miterLimit=2;ctx.lineWidth=weight;ctx.strokeStyle=edge;ctx.stroke(p);}
                ctx.fillStyle=fill;ctx.fill(p,'evenodd');ctx.globalAlpha=1;
            }
            art.forEach(({palette,main,cuts,facets,sparks},index)=>{
                const [ink,mid,body,hue,rim]=palette;
                ctx.fillStyle=gradient(3,3,84,93,'#101623',ink,mid,ink);
                ctx.fillRect(-1,-1,102,102);
                // Bevels are cut into the background. Keep corners quiet for the HUD timer.
                ctx.save();
                if(index%4===1||index%4===2){ctx.translate(100,0);ctx.scale(-1,1);}
                switch (index%3) {
                  case 0:
                    layer('M-1 99L31 -1H93L54 57 93 26 61 101H7Z',gradient(60,88,32,1,mid,body,hue));
                    layer('M-1 87L46 9 21 71 52 44 12 102H0Z M90 101L100 62V101Z',body);
                    layer('M12 101L34 59 22 95 64 66 32 101Z M31 0H42L24 31Z',hue);
                    break;
                  case 1:
                    layer('M-2 72L38 -1H95L47 52 87 41 44 104H-2Z',gradient(25,95,72,13,mid,body,hue));
                    layer('M-2 20L20 10 0 42Z M59 102L101 38 101 87Z',body);
                    layer('M-1 82L15 58 11 72 49 59 0 94Z M101 62L64 100H73Z',hue);
                    break;
                  default:
                    layer('M0 0H45L53 20 70 0H100V24L50 101 0 43Z',gradient(15,8,85,78,hue,mid,body));
                    layer('M-1 36L53 62 101 21V45L52 99 0 69Z',body);
                    layer('M-1 57L54 92 32 85 0 72Z M102 56L70 71 101 39Z',hue);
                }
                layer('M-5 89L106 28 45 65Z M75 -1H80L22 101 42 56Z M0 52L27 44 0 57Z',ink,0,null,.43);
                layer('M42 -2L24 49 26 30Z M101 9L58 65 91 15Z M1 99L72 73 62 79Z',rim,0,null,.53);
                ctx.restore();
                ctx.save();ctx.translate(1.4,3.2);
                layer(main,'#050c19',5,'#050c19',.71);ctx.restore();
                layer(main,gradient(0,16,53,110,'#fff','#fff','#fff',rim),2.6,ink);
                layer(cuts,gradient(14,33,80,83,ink,'#091121',mid));
                layer(facets,gradient(64,3,41,97,rim,hue,body),1.45,ink);
                layer(sparks,'#fff',1,ink);
                // Matte edge falls outside the drawing. Avoid sampling a neighbouring tile.
                ctx.strokeStyle=ink;ctx.lineWidth=2;ctx.strokeRect(0,0,100,100);
                atlas.drawImage(ctx.canvas,index%n*tile,Math.floor(index/n)*tile,tile,tile);
            });
            return atlas.canvas.toDataURL('image/png').split(',')[1];
        },art);
        fs.writeFileSync(filename,Buffer.from(output,'base64'));
    } finally { await browser.close(); }
}
if(require.main===module) {
    const dep=path.resolve(__dirname, '../../../tools/browser-dependencies.cjs');
    const {chromium}=require(fs.existsSync(dep)?dep:'playwright');
    const output=process.argv[2]||path.resolve(__dirname,'../../unity/Assets/Resources/FrontEnd/BuffAtlas.png');
    if(art.length!==64 && !process.argv[2])throw new Error('Incomplete status atlas');
    bake(output,chromium).then(()=>console.log(art.length,'status signs')).catch(e=>{console.error(e);process.exitCode=1;});
}
module.exports=art;
