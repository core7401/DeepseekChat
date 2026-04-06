(() => {
	const shell = document.querySelector(".chat-shell");
	if (!shell) {
		return;
	}

	const messagesEl = document.getElementById("messages");
	const docsEl = document.getElementById("documentsList");
	const convListEl = document.getElementById("conversationsList");
	const convTitleEl = document.getElementById("conversationTitle");
	const newConversationButton = document.getElementById("newConversationButton");
	const renameConversationButton = document.getElementById("renameConversationButton");
	const deleteConversationButton = document.getElementById("deleteConversationButton");
	const form = document.getElementById("chatForm");
	const promptEl = document.getElementById("prompt");
	const modelEl = document.getElementById("model");
	const filesEl = document.getElementById("files");
	const submitButton = document.getElementById("submitButton");

	let conversationId = "00000000-0000-0000-0000-000000000000";
	let conversations = [];

	function addMessage(role, content) {
		const item = document.createElement("article");
		item.className = `message ${role}`;
		item.textContent = content;
		messagesEl.appendChild(item);
		messagesEl.scrollTop = messagesEl.scrollHeight;
	}

	function renderDocuments(documents) {
		docsEl.innerHTML = "";
		if (!documents || documents.length === 0) {
			const li = document.createElement("li");
			li.textContent = "Aucun document pour le moment";
			docsEl.appendChild(li);
			return;
		}

		documents.forEach((doc) => {
			const li = document.createElement("li");
			const sizeKb = Math.max(1, Math.round(doc.length / 1024));
			li.textContent = `${doc.fileName} (${sizeKb} Ko)`;
			docsEl.appendChild(li);
		});
	}

	function renderConversations() {
		convListEl.innerHTML = "";

		if (!conversations.length) {
			const li = document.createElement("li");
			li.className = "conversation-empty";
			li.textContent = "Aucune conversation";
			convListEl.appendChild(li);
			return;
		}

		conversations.forEach((conv) => {
			const li = document.createElement("li");
			li.className = "conversation-item";
			if (conv.id === conversationId) {
				li.classList.add("active");
			}

			const btn = document.createElement("button");
			btn.type = "button";
			btn.textContent = conv.title;
			btn.title = conv.lastMessagePreview || conv.title;
			btn.addEventListener("click", () => loadConversation(conv.id));
			li.appendChild(btn);
			convListEl.appendChild(li);
		});
	}

	async function loadConversations() {
		const response = await fetch("/api/chat/conversations");
		if (!response.ok) {
			return;
		}

		conversations = await response.json();
		renderConversations();
	}

	function findCurrentConversationTitle() {
		const match = conversations.find((x) => x.id === conversationId);
		return match ? match.title : "Nouveau chat";
	}

	function setCurrentConversationTitle(title) {
		convTitleEl.textContent = title;
		const match = conversations.find((x) => x.id === conversationId);
		if (match) {
			match.title = title;
		}
		renderConversations();
	}

	async function loadConversation(targetConversationId) {
		const response = await fetch(`/api/chat/bootstrap?conversationId=${encodeURIComponent(targetConversationId)}`);
		if (!response.ok) {
			addMessage("assistant", "Impossible de charger cette conversation.");
			return;
		}

		const data = await response.json();
		conversationId = data.conversationId;
		messagesEl.innerHTML = "";

		if (data.messages.length === 0) {
			addMessage("assistant", "Je suis pret. Envoie ton prompt et tes documents.");
		} else {
			data.messages.forEach((m) => addMessage(m.role, m.content));
		}

		setCurrentConversationTitle(data.conversationTitle || findCurrentConversationTitle());
		renderDocuments(data.documents);
	}

	async function bootstrap() {
		const response = await fetch("/api/chat/bootstrap");
		if (!response.ok) {
			addMessage("assistant", "Impossible de charger l'historique.");
			return;
		}

		const data = await response.json();
		conversationId = data.conversationId;
		messagesEl.innerHTML = "";

		if (data.messages.length === 0) {
			addMessage("assistant", "Je suis pret. Envoie ton prompt et tes documents.");
		} else {
			data.messages.forEach((m) => addMessage(m.role, m.content));
		}

		renderDocuments(data.documents);
		setCurrentConversationTitle(data.conversationTitle || "Nouveau chat");
		await loadConversations();
	}

	form.addEventListener("submit", async (event) => {
		event.preventDefault();

		const prompt = promptEl.value.trim();
		if (!prompt) {
			return;
		}

		addMessage("user", prompt);
		submitButton.disabled = true;
		submitButton.textContent = "Generation en cours...";

		const fd = new FormData();
		fd.append("conversationId", conversationId);
		fd.append("prompt", prompt);
		fd.append("model", modelEl.value || shell.dataset.defaultModel || "deepseek-llm:latest");
		Array.from(filesEl.files).forEach((file) => fd.append("files", file));

		try {
			const response = await fetch("/api/chat/send", {
				method: "POST",
				body: fd
			});

			if (!response.ok) {
				const text = await response.text();
				addMessage("assistant", `Erreur API: ${text}`);
			} else {
				const data = await response.json();
				conversationId = data.conversationId;
				addMessage("assistant", data.assistantReply);
				setCurrentConversationTitle(data.conversationTitle || "Nouveau chat");
				renderDocuments(data.documents);
				await loadConversations();
				promptEl.value = "";
				filesEl.value = "";
			}
		} catch {
			addMessage("assistant", "Erreur reseau en appelant le backend.");
		} finally {
			submitButton.disabled = false;
			submitButton.textContent = "Envoyer a Deepseek";
		}
	});

	newConversationButton.addEventListener("click", async () => {
		const response = await fetch("/api/chat/conversations", { method: "POST" });
		if (!response.ok) {
			return;
		}

		const created = await response.json();
		conversationId = created.id;
		messagesEl.innerHTML = "";
		addMessage("assistant", "Nouvelle conversation creee. Tu peux envoyer ton prompt.");
		renderDocuments([]);
		setCurrentConversationTitle(created.title || "Nouveau chat");
		await loadConversations();
	});

	renameConversationButton.addEventListener("click", async () => {
		if (!conversationId) {
			return;
		}

		const currentTitle = findCurrentConversationTitle();
		const nextTitle = window.prompt("Nouveau titre de conversation:", currentTitle || "Nouveau chat");
		if (!nextTitle || !nextTitle.trim()) {
			return;
		}

		const response = await fetch(`/api/chat/conversations/${conversationId}/title`, {
			method: "PATCH",
			headers: { "Content-Type": "application/json" },
			body: JSON.stringify({ title: nextTitle.trim() })
		});

		if (!response.ok) {
			addMessage("assistant", "Impossible de renommer cette conversation.");
			return;
		}

		setCurrentConversationTitle(nextTitle.trim());
		await loadConversations();
	});

	deleteConversationButton.addEventListener("click", async () => {
		if (!conversationId) {
			return;
		}

		if (!window.confirm("Supprimer cette conversation et tout son historique ?")) {
			return;
		}

		const response = await fetch(`/api/chat/conversations/${conversationId}`, { method: "DELETE" });
		if (!response.ok) {
			addMessage("assistant", "Suppression impossible pour cette conversation.");
			return;
		}

		await loadConversations();
		if (conversations.length > 0) {
			await loadConversation(conversations[0].id);
		} else {
			const createdResponse = await fetch("/api/chat/conversations", { method: "POST" });
			if (!createdResponse.ok) {
				return;
			}

			const created = await createdResponse.json();
			conversationId = created.id;
			messagesEl.innerHTML = "";
			renderDocuments([]);
			addMessage("assistant", "Conversation supprimee. Nouvelle conversation prete.");
			setCurrentConversationTitle(created.title || "Nouveau chat");
			await loadConversations();
		}
	});

	bootstrap();
})();
