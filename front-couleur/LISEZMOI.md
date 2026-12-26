# Front Couleur

Paintball en réalité augmentée pour iPhone (ARKit) et Android (ARCore). Jeu original : nom, armes, robots, sons et interface sont faits pour lui.

## Ouvrir et essayer sur PC
1. Installe Unity Hub, puis Unity 6.3 (6000.3) avec les modules « Android Build Support » et « iOS Build Support ».
2. Unity Hub > Add > Add project from disk > ce dossier. La première ouverture est longue : Unity télécharge AR Foundation, puis le jeu crée sa scène et ses réglages tout seul.
3. Appuie sur Lecture : le jeu tourne dans une pièce simulée. Clic droit maintenu + ZQSD (ou WASD) pour bouger.
Si quelque chose manque : menu « Front Couleur > 1. Installer ou réparer les réglages ».

## Android
Menu « Front Couleur > 2. Construire l'APK Android ». Le fichier arrive dans Builds/. Copie-le sur le téléphone et ouvre-le.

## iPhone
Apple impose un Mac pour l'étape finale. Deux solutions :
- Avec un Mac : menu « Front Couleur > 3 », ouvre Builds/iOS/Unity-iPhone.xcodeproj dans Xcode, choisis ton compte dans Signing, puis Run.
- Sans Mac : .github/workflows/front-couleur.yml (à la racine du dépôt) fabrique l'application sur les Mac de GitHub. Elle s'installe depuis un PC avec un outil de sideload et ton compte Apple. Avec un compte gratuit, il faut la réinstaller tous les 7 jours.

## Entre potes
Même Wi-Fi ou partage de connexion. L'hôte donne son code de 9 caractères, puis chacun scanne l'image de son écran : les téléphones partagent alors le même terrain. Tout reste sur le réseau local, sans serveur ni compte.

## Où régler quoi
- Regles.cs : armes, dégâts, règles du multijoueur
- Jeu.cs : modes, objectifs, écrans
- Cibles.cs : robots, cibles, abris
- MondeAR.cs : caméra, surfaces, profondeur, repère partagé
- Tirs.cs et Formes.cs : billes, peinture, modèles
- ArmeVue.cs, Sons.cs, Interface.cs, Match.cs, Reseau.cs, Balistique.cs, Progression.cs : le reste

Polices : Saira Condensed (licence OFL).
