# Manuel Utilisateur - Deepseek Chat

## 1. Objectif
Deepseek Chat permet de:
- envoyer un prompt en langage naturel
- joindre des documents (texte, PDF, DOCX)
- recevoir une reponse generee par Ollama (modele deepseek-llm:latest)
- conserver l'historique des conversations

## 2. Acces a l'application
- URL: http://localhost:8080
- Environnement cible: Docker Compose (service deepseek)

## 3. Ecran principal
L'interface est composee de:
- barre laterale gauche
: liste des conversations, boutons Nouveau, Renommer, Supprimer
- zone centrale
: fil des messages (utilisateur et assistant)
- formulaire bas de page
: prompt, modele Ollama, upload de documents

## 4. Flux d'utilisation
### 4.1 Creer une conversation
1. Cliquer sur Nouveau.
2. Une conversation vide est creee et selectionnee.

### 4.2 Envoyer un prompt
1. Saisir le prompt dans le champ Ton prompt.
2. Verifier le modele (par defaut deepseek-llm:latest).
3. Cliquer sur Envoyer a Deepseek.

### 4.3 Ajouter des documents
1. Cliquer sur Documents.
2. Selectionner un ou plusieurs fichiers.
3. Envoyer le prompt.
4. Les documents apparaissent dans Documents recus.

### 4.4 Renommer une conversation
1. Selectionner une conversation.
2. Cliquer sur Renommer.
3. Saisir un nouveau titre.

### 4.5 Supprimer une conversation
1. Selectionner une conversation.
2. Cliquer sur Supprimer.
3. Confirmer la suppression.

## 5. Formats de documents supportes
- Texte: .txt, .md, .csv, .json, .log, .xml, .yaml, .yml
- Bureautique: .docx
- PDF: .pdf

## 6. Comportements importants
- Les fichiers trop volumineux sont ignores (limite backend).
- Le contenu de document peut etre tronque pour limiter la taille du prompt.
- Si aucun texte exploitable n'est extrait, un message explicatif est ajoute.

## 7. Messages d'erreur frequents
- Erreur API
: verifier que le service deepseek est demarre.
- Erreur reseau
: verifier Docker Desktop et les ports 8080/5432.
- Reponse Ollama indisponible
: verifier que Ollama est lance localement et que le modele est installe.

## 8. Bonnes pratiques utilisateur
- Utiliser des prompts explicites avec contexte et objectif.
- Joindre des documents cibles plutot qu'un grand volume heterogene.
- Renommer les conversations pour faciliter la recherche ulterieure.
