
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

    
    // thành
    window.currentPartnerId = null; // Hoặc chỉ cần bỏ 'let' nếu nó ở ngoài scope function
    // Ket noi den server
    const socket = new WebSocket('wss://localhost:7052/ws');

    // === 2. NHAN TIN NHAN TU SERVER ===
    socket.onmessage = (event) => {
        try {
            const data = JSON.parse(event.data);
            console.log(data);

            display(data); // vẫn hiển thị tin nhắn trong chat chính

            // Xác định partnerId trong inbox
            let partnerId;
            if (data.senderId === currentUserId)
                partnerId = data.receiverId;
            else
                partnerId = data.senderId;
            updateInboxPreview(partnerId, data.content, data.sentAt, data.senderId,data.type);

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
        window.currentPartnerId = parseInt(targetLink.dataset.partnerId);
        //currentPartnerId = parseInt(targetLink.dataset.partnerId);
        chatPartnerName.innerText = `${targetLink.querySelector('h5').innerText}`;
        // code như concak
        // gia ân là thằng l nào?

        const chatPanel = document.getElementById('chatPanel');
        chatPanel.classList.remove('d-none');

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
    window.loadChatHistory = loadChatHistory; // ← QUAN TRỌNG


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
        const senderName = isMyMessage ? 'Bạn' : `${chatPartnerName.innerText}`;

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
        const senderName = isMyMessage ? 'Bạn' : `${chatPartnerName.innerText}`;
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
function updateInboxPreview(partnerId, messageContent, sentAt, senderId,type) {
    // Lấy ID đối tác đang mở trong khung chat chính (nếu có)
    // Giả sử biến này là toàn cục (window.currentPartnerId) hoặc được định nghĩa ở cấp cao hơn
    const activePartnerId = window.currentPartnerId;
    //
    
    // 1. Cập nhật nội dung tin nhắn cuối cùng
    const lastMsgEl = document.querySelector(`.last-message[data-partner-id='${partnerId}']`);
    if (lastMsgEl) {
        // Nếu tin nhắn là ảnh/file, bạn có thể muốn hiển thị một chuỗi khác ở đây
        // Ví dụ: lastMsgEl.textContent = 'Đã gửi một bức ảnh.';
        lastMsgEl.textContent = type=="CHAT"?messageContent:"ảnh";
    }

    // 2. Cập nhật thời gian hiển thị
    const parentA = lastMsgEl?.closest('a');
    const timeEl = parentA?.querySelector('small');
    if (timeEl) {
        const date = new Date(sentAt);
        const formatted = `${date.getDate().toString().padStart(2, '0')}/${(date.getMonth() + 1).toString().padStart(2, '0')} ${date.getHours()}:${date.getMinutes().toString().padStart(2, '0')}`;
        timeEl.textContent = formatted;
    }

    // 3. Nếu là tin nhắn từ người khác, thêm badge "Mới"

    if (senderId !== currentUserId && !parentA.classList.contains('active')) {

        let badge = parentA.querySelector('.badge');

        if (!badge) {

            badge = document.createElement('span');

            badge.className = 'badge bg-danger rounded-pill';

            badge.textContent = 'Mới';

            parentA.appendChild(badge);

        }

    }
    else {
        const existingBadge = parentA.querySelector('.badge');
        if (existingBadge) {
            existingBadge.remove();
        }
    }
    

}


