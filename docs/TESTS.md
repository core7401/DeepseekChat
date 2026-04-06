# Strategie de Tests - Deepseek Chat

## 1. Niveaux de tests
### 1.1 Unitaires
Projet:
- tests/DeepseekChat.UnitTests

Objectif:
- valider la logique locale sans host web complet

Cas couverts:
- extraction texte fichier texte
- extension non supportee
- extraction DOCX

### 1.2 Integration
Projet:
- tests/DeepseekChat.IntegrationTests

Objectif:
- valider les endpoints API et la persistance avec host in-memory

Cas couverts:
- bootstrap conversation
- envoi prompt + document
- verification messages user/assistant persistants

### 1.3 E2E (HTTP)
Projet:
- tests/DeepseekChat.E2ETests

Objectif:
- valider un parcours utilisateur complet

Cas couverts:
- rendu de la page principale
- cycle conversation: create -> send -> rename -> list -> delete

## 2. Execution
Depuis chaque projet:
- dotnet test

Execution globale en sequence:
1. tests/DeepseekChat.UnitTests
2. tests/DeepseekChat.IntegrationTests
3. tests/DeepseekChat.E2ETests

## 3. Isolation de test
- Environnement ASPNETCORE: Testing
- EF Core: provider InMemory en test
- Ollama: client mocke pour reproductibilite

## 4. Qualite de la suite
- Tests rapides
- Pas de dependance obligatoire a un service externe reelle
- Couverture des flux critiques backend/API

## 5. Evolutions recommandees
- Ajouter assertions sur format de reponse LLM
- Ajouter tests front browser reels (Playwright)
- Ajouter collecte couverture (coverlet + report)
