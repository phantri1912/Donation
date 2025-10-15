document.addEventListener('DOMContentLoaded', () => {
    // === 1. KHOI TAO BIEN & KET NOI WEBSOCKET ===
    const messagesDiv = document.getElementById('messages');
    const inboxList = document.getElementById('inboxList');
    const messageInput = document.getElementById('messageInput');
    const sendButton = document.getElementById('sendButton');
    const chatPartnerName = document.getElementById('chatPartnerName');

    let currentPartnerId = null;

    // Ket noi den server
    const socket = new WebSocket('wss://localhost:7052/ws');

    // === 2. NHAN TIN NHAN TU SERVER ===
    socket.onmessage = (event) => {
        try {
            const data = JSON.parse(event.data);
            if (data.type == 'CHAT' ) {
;              
                displayMessage(data);
            }
        } catch (e) {
            console.error('Loi JSON:', event.data, e);
        }
    };

    // === 3. CHON DOI TAC CHAT ===
    inboxList.addEventListener('click', async (e) => {
        const targetLink = e.target.closest('a');
        if (!targetLink) return;

        document.querySelectorAll('#inboxList a').forEach(el => el.classList.remove('active'));
        targetLink.classList.add('active');

        currentPartnerId = parseInt(targetLink.dataset.partnerId);
        chatPartnerName.innerText = `Chat với ${targetLink.querySelector('h5').innerText}`;

        await loadChatHistory(currentPartnerId);
    });

    // === 4. TAI LICH SU TIN NHAN ===
    async function loadChatHistory(partnerId) {
        if (!partnerId) return;
        try {
            const res = await fetch(`/api/Chat/History/${partnerId}`);
            const messages = await res.json();

            messagesDiv.innerHTML = '';
            messages.forEach(msg => displayMessage(msg));
            messagesDiv.scrollTop = messagesDiv.scrollHeight;
        } catch (e) {
            console.error('Loi khi tai lich su:', e);
        }
    }

    // === 5. HIEN THI TIN NHAN ===
    function displayMessage(msg) {
        const isMyMessage = (msg.senderId === currentUserId);
        const side = isMyMessage ? 'right' : 'left';
        const bubbleClass = isMyMessage ? 'right' : 'left';
        const senderName = isMyMessage ? 'Bạn' : `User ${msg.senderId}`;

        const messageHtml = `
            <div class="chat-message ${side}">
                <div class="chat-bubble ${bubbleClass}">
                    <strong>${senderName}:</strong> ${msg.content}
                    <div class="chat-time">${new Date(msg.sentAt).toLocaleTimeString()}</div>
                </div>
            </div>
        `;
        messagesDiv.innerHTML += messageHtml;
        messagesDiv.scrollTop = messagesDiv.scrollHeight;
    }

    // === 6. GUI TIN NHAN ===
    sendButton.addEventListener('click', sendMessage);
    messageInput.addEventListener('keypress', (e) => {
        if (e.key === 'Enter') sendMessage();
    });

    function sendMessage() {
        const content = messageInput.value.trim();
        if (!content || !currentPartnerId) return;

        const messageObject = {
            type: 'CHAT',
            receiverId: currentPartnerId,
            content: content
        };

        if (socket.readyState === WebSocket.OPEN) {
            socket.send(JSON.stringify(messageObject));
            messageInput.value = '';
        } else {
            console.error('WebSocket chua mo.');
        }
    }
});
