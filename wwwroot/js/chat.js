
document.addEventListener('DOMContentLoaded', () => {

    // === 1. KHOI TAO BIEN & KET NOI WEBSOCKET ===
    const messagesDiv = document.getElementById('messages');
    const inboxList = document.getElementById('inboxList');
    const messageInput = document.getElementById('messageInput');
    const sendButton = document.getElementById('sendButton');
    const imageButton = document.getElementById('imageButton');
    const chatPartnerName = document.getElementById('chatPartnerName');
    const fileInput = document.getElementById('fileInput');
    
    //const currentUserId = parseInt(document.getElementById('currentUserId').value);

    let currentPartnerId = null;

    // Ket noi den server
    const socket = new WebSocket('wss://localhost:7052/ws');

    // === 2. NHAN TIN NHAN TU SERVER ===
    socket.onmessage = (event) => {
        try {
            const data = JSON.parse(event.data);
            console.log(data);
            console.log(currentUserId);
             display(data);
            
        } catch (e) {
            console.error('Loi JSON:', event.data, e);
        }
    };

    // === 3. CHON DOI TAC CHAT ===
    inboxList.addEventListener('click', async (e) => {
       
        //document.getElementById("chatPanel").classList.remove(" d-none");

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
            messages.forEach(msg => display(msg));
            messagesDiv.scrollTop = messagesDiv.scrollHeight;
           
            await markMessagesAsRead(messages, partnerId);

        } catch (e) {
            console.error('Loi khi tai lich su:', e);
        }
    }

    // === 5. HIEN THI TIN NHAN ===
    function display(msg) {
        const type = msg.type || msg.messageType;  // dung cho ca truong hop tu WS va DB
        

        if (type === 'CHAT') {
            displayMessage(msg);
        } else if (type === 'IMAGE') {
            displayImageMessage(msg);
        }
    }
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
    function displayImageMessage(msg) {
        const isMyMessage = (msg.senderId === currentUserId);
        const side = isMyMessage ? 'right' : 'left';
        const bubbleClass = isMyMessage ? 'right' : 'left';
        const senderName = isMyMessage ? 'Bạn' : `User ${msg.senderId}`;
        const messageHtml = `
            <div class="chat-message ${side}">
                <div class="chat-bubble ${bubbleClass}">
                    <strong>${senderName}:</strong> <br/>
                    <img src="${msg.content}" alt="Image" style="max-width: 200px; max-height: 200px;"/>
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
            console.log(JSON.stringify(messageObject));
            socket.send(JSON.stringify(messageObject));
            messageInput.value = '';
        } else {
            console.error('WebSocket chua mo.');
        }
    }
    // === 7. GUI ANH ===
    imageButton.addEventListener('click', () => fileInput.click());
    fileInput.addEventListener('change', () => {
        console.log("da vao", fileInput);
        const file = fileInput.files[0];

        if (!file || !currentPartnerId) return;
        const meta = {
            type: "IMAGE",
            senderId: currentUserId,
            receiverId: currentPartnerId,
            fileName: file.name,
        };
        console.log(meta);
        socket.send(JSON.stringify(meta));
        const reader = new FileReader();
        reader.onload = () => {
           
             console.log(reader.result) 
             socket.send(reader.result); // gửi nhị phân
        };

        reader.readAsArrayBuffer(file);
        fileInput.value = '';
    });
});
// === HÀM GỌI API ĐÁNH DẤU ĐÃ ĐỌC ===
async function markMessagesAsRead(messages, currentPartnerId) {
    if (!messages || messages.length === 0) return;

    const requestBody = {
        currentUserId: currentUserId,
        partnerId: currentPartnerId
    };
    console.log(currentUserId);
    console.log(currentPartnerId);
    try {
        const res = await fetch(`/api/Chat/MarkAsRead`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(requestBody)
        });

        if (res.ok) {
            const data = await res.json();
            console.log(`Đã cập nhật ${data.updated} tin nhắn thành đã đọc`);
        } else {
            console.error('Không thể đánh dấu đã đọc');
        }
    } catch (e) {
        console.error('Lỗi khi gọi API MarkMessagesAsRead:', e);
    }
}
