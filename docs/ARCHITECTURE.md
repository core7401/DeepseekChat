# Architecture - Deepseek Chat

## 1. Vue d'ensemble
Application web ASP.NET Core MVC exposee en conteneur Docker, avec persistance PostgreSQL et integration Ollama.

Composants:
- Frontend MVC + JavaScript
- API backend (controllers)
- Services applicatifs (Ollama, extraction documents)
- Persistance EF Core + PostgreSQL
- Infrastructure Docker Compose

## 2. Couches logiques
### 2.1 Presentation
- Vue principale chat
- Scripts frontend pour conversations, messages, upload
- Styles CSS responsives

### 2.2 API
Endpoints principaux:
- GET /api/chat/bootstrap
- POST /api/chat/send
- GET /api/chat/conversations
- POST /api/chat/conversations
- PATCH /api/chat/conversations/{id}/title
- DELETE /api/chat/conversations/{id}

### 2.3 Services
- IOllamaClient / OllamaClient
: appel HTTP vers Ollama /api/generate
- IDocumentTextExtractor / DocumentTextExtractor
: extraction texte selon extension (txt, pdf, docx, etc.)

### 2.4 Persistance
- AppDbContext (EF Core)
- Entites:
  - Conversation
  - ChatMessage
  - UploadedDocument

## 3. Flux principal de requete
1. Le frontend envoie prompt + fichiers via multipart/form-data.
2. Le backend enregistre les documents et extrait le texte.
3. Le backend construit un contexte (historique + documents recents).
4. Ollama genere la reponse.
5. La reponse assistant est enregistree puis retournee au frontend.

## 4. Stockage
- Base PostgreSQL
: metadata conversation, messages, documents
- Systeme de fichiers conteneur
: contenu binaire des fichiers uploades

## 5. Deploiement
- Service deepseek
: application ASP.NET Core
- Service deepseek-postgres
: base PostgreSQL
- Reseau Docker local et volumes persistants

## 6. Testabilite
- Environnement Testing
: DbContext InMemory
- WebApplicationFactory
: tests integration et E2E sans dependances externes reelles
- Mock Ollama client
: stabilite des tests
