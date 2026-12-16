# ColorSubjector — extension DevToys

Sélecteur, convertisseur et générateur de palettes de couleurs pour [DevToys 2](https://devtoys.app).

## Fonctionnalités

- **Saisie libre** : `#3b82f6`, `#38f`, `#3b82f680`, `rgb(59 130 246)`, `rgba(59, 130, 246, .5)`,
  `hsl(217 91% 60%)`, `hsv(217, 76%, 96%)`, `hwb(…)`, `cmyk(76%, 47%, 0%, 4%)`, `lab(…)`, `lch(…)`,
  `oklab(…)`, `oklch(62% 0.19 260)`, noms CSS (`tomato`), `0xFF3B82F6`, `59, 130, 246`…
- **Sélecteur graphique** (bouton « Ouvrir le sélecteur de couleur… ») et bouton **Aléatoire**.
- **Conversions** vers 17 formats ; un clic sur une ligne copie la valeur.
- **Contraste WCAG** de la couleur avec un texte blanc / noir, et le texte recommandé.
- **Nuances 50 → 950** (façon Tailwind, calculées en OKLCH autour de votre couleur).
- **Variantes** : teintes, ombres et tons de 10 % à 90 %.
- **Harmonies** : complémentaire, complémentaires adjacentes, analogues, triadique, tétradique, carré, monochrome.
- **Palette pour site web**, en thème clair et en thème sombre : fond, surface, bordure, texte, primaire, secondaire,
  accent, lien, états (succès, avertissement, erreur, info). Les couleurs sont ajustées pour respecter les contrastes,
  avec une maquette de site et un tableau de vérification WCAG.
- **Export** : variables CSS, SCSS, Tailwind v4 (`@theme`), Tailwind v3 (config), JSON.
- **Détection intelligente** : si le presse-papiers contient une couleur, DevToys propose l'outil.

Dans l'aperçu, un clic sur une couleur copie son code HEX, et le bouton ↺ en fait la nouvelle couleur de base.

## Installation

1. `dotnet pack -c Release` : le paquet est créé dans `bin/Release/ColorSubjector.DevToys.1.0.0.nupkg`.
2. Dans DevToys : **Paramètres → Gérer les extensions → Installer une extension**, puis choisir le `.nupkg`.
3. Redémarrer DevToys : l'outil **Couleurs** apparaît dans le groupe *Convertisseurs*.

## Développement

- Ciblage : `net8.0` (DevToys 2.x tourne sur .NET 8), `DevToys.Api` 2.0.9-preview.
- Débogage : la variable d'environnement `DevToysGuiDebugEntryPoint` doit pointer vers `DevToys.exe`. Lancez ensuite
  le profil « Lancer DevToys Debug » de VS Code ou « DevToys GUI » de Visual Studio, qui passent `EXTRAPLUGIN=bin/Debug/net8.0`.
- `_archive/` contient les anciens fichiers du projet de démonstration ; ils ne sont pas compilés.
