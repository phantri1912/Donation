// Khởi tạo các biến toàn cục (đã được định nghĩa trong Layout hoặc chat.js)
const currentUserIdEl = document.getElementById('currentUserId');
const currentUserId = currentUserIdEl ? parseInt(currentUserIdEl.value) : null;

let floatingPartnerId = null;

// Khởi tạo WebSocket cho floating chat. 
const floatingSocket = new WebSocket('wss://localhost:7052/ws');

// === 1. BIẾN & THÀNH PHẦN DOM ===
const chatBubbleContainer = document.getElementById('floating-chat-bubble');
const chatIcon = document.getElementById('chat-icon');
const chatWindow = document.getElementById('floating-chat-window');
const closeButton = document.getElementById('close-floating-chat');
const floatingMessagesDiv = document.getElementById('floating-messages');
const floatingMessageInput = document.getElementById('floatingMessageInput');
const floatingSendButton = document.getElementById('floatingSendButton');
const floatingChatPartnerName = document.getElementById('floatingChatPartnerName');

// === NEW: Biến DOM cho gửi ảnh ===
const floatingImageButton = document.getElementById('floatingImageButton');
const floatingFileInput = document.getElementById('floatingFileInput');


// === 2. HÀM MỞ BONG BÓNG CHAT ===
window.openFloatingChat = async (partnerId, partnerName = 'Người dùng') => {
    // ... (Logic đã có)
    chatIcon.classList.add('d-none');
    chatWindow.classList.remove('d-none');
    chatBubbleContainer.classList.remove('d-none');

    floatingPartnerId = partnerId;
    floatingChatPartnerName.textContent = `Trò chuyện với ${partnerName}`;
    await loadFloatingChatHistory(partnerId);
};

window.openFloatingChatAndSave = (partnerId, partnerName) => {
    localStorage.setItem('floatingChatPartnerId', partnerId);
    localStorage.setItem('floatingChatPartnerName', partnerName);
    window.openFloatingChat(partnerId, partnerName);
}

// === 3. HÀM LOAD LỊCH SỬ CHAT ===
async function loadFloatingChatHistory(partnerId) {
    if (!partnerId) return;
    try {
        const res = await fetch(`/api/Chat/History/${partnerId}`);
        const messages = await res.json();

        floatingMessagesDiv.innerHTML = '';
        messages.forEach(msg => display(msg));
        floatingMessagesDiv.scrollTop = floatingMessagesDiv.scrollHeight;

        if (window.markMessagesAsRead) {
            await window.markMessagesAsRead(messages, partnerId);
        }

    } catch (e) {
        console.error('Lỗi khi tải lịch sử chat nổi:', e);
    }
}

// === 4. HÀM CHÍNH HIỂN THỊ TIN NHẮN (Giữ nguyên logic cũ) ===
function display(msg) {
    const type = msg.type || msg.messageType;
    if (type === 'CHAT') {
        displayTextMessage(msg);
    } else if (type === 'IMAGE') {
        displayImageMessage(msg);
    }
}

function displayTextMessage(msg) {
    // ... (Logic hiển thị tin nhắn Text)
    const isMyMessage = (msg.senderId === currentUserId);
    const side = isMyMessage ? 'right' : 'left';
    const bubbleClass = isMyMessage ? 'right' : 'left';
    const partnerName = floatingChatPartnerName.textContent.replace('Trò chuyện với ', '');
    const senderName = isMyMessage ? 'Bạn' : partnerName;

    const messageHtml = `
        <div class="floating-chat-message ${side}">
            <div class="floating-chat-bubble ${bubbleClass}">
                <strong>${senderName}:</strong> ${msg.content}
                <span class="floating-chat-time">${new Date(msg.sentAt).toLocaleTimeString()}</span>
            </div>
        </div>
    `;
    floatingMessagesDiv.innerHTML += messageHtml;
    floatingMessagesDiv.scrollTop = floatingMessagesDiv.scrollHeight;
}

function displayImageMessage(msg) {
    // ... (Logic hiển thị tin nhắn Ảnh)
    const isMyMessage = (msg.senderId === currentUserId);
    const side = isMyMessage ? 'right' : 'left';
    const bubbleClass = isMyMessage ? 'right' : 'left';
    const partnerName = floatingChatPartnerName.textContent.replace('Trò chuyện với ', '');
    const senderName = isMyMessage ? 'Bạn' : partnerName;

    const messageHtml = `
        <div class="floating-chat-message ${side}">
            <div class="floating-chat-bubble ${bubbleClass}">
                <strong>${senderName}:</strong> <br/>
                <img src="${msg.content}" alt="Image" style="max-width: 150px; max-height: 150px; border-radius: 8px; margin-top: 5px;"/>
                <span class="floating-chat-time">${new Date(msg.sentAt).toLocaleTimeString()}</span>
            </div>
        </div>
    `;
    floatingMessagesDiv.innerHTML += messageHtml;
    floatingMessagesDiv.scrollTop = floatingMessagesDiv.scrollHeight;
}


// === 5. XỬ LÝ GỬI TIN NHẮN TEXT ===
floatingSendButton.addEventListener('click', sendFloatingMessage);
floatingMessageInput.addEventListener('keypress', (e) => {
    if (e.key === 'Enter') sendFloatingMessage();
});

function sendFloatingMessage() {
    const content = floatingMessageInput.value.trim();
    if (!content || !floatingPartnerId) return;

    // ... (Logic gửi tin nhắn TEXT đã có)
    const messageObject = {
        type: 'CHAT',
        receiverId: floatingPartnerId,
        content: content
    };

    if (floatingSocket.readyState === WebSocket.OPEN) {
        floatingSocket.send(JSON.stringify(messageObject));
        floatingMessageInput.value = '';
    } else {
        console.error('WebSocket cho floating chat chưa mở.');
    }
}

// ===================================
// === 6. XỬ LÝ GỬI HÌNH ẢNH (NEW) ===
// ===================================

floatingImageButton.addEventListener('click', () => floatingFileInput.click());

floatingFileInput.addEventListener('change', sendImage);

function sendImage() {
    const file = floatingFileInput.files[0];

    if (!file || !floatingPartnerId) return;

    // 1. Gửi metadata qua WebSocket
    const meta = {
        type: "IMAGE",
        senderId: currentUserId,
        receiverId: floatingPartnerId,
        fileName: file.name,
    };

    if (floatingSocket.readyState === WebSocket.OPEN) {
        console.log("Gửi meta data ảnh:", meta);
        floatingSocket.send(JSON.stringify(meta));

        // 2. Gửi file nhị phân
        const reader = new FileReader();
        reader.onload = () => {
            console.log("Gửi ArrayBuffer ảnh...");
            floatingSocket.send(reader.result); // gửi nhị phân
        };

        reader.readAsArrayBuffer(file);
        floatingFileInput.value = ''; // Reset input file
    } else {
        console.error('WebSocket chưa mở để gửi ảnh.');
    }
}


// === 7. XỬ LÝ SỰ KIỆN WS NHẬN TIN NHẮN ===
floatingSocket.onmessage = (event) => {
    try {
        const data = JSON.parse(event.data);

        if (data.senderId === floatingPartnerId || data.receiverId === floatingPartnerId) {
            display(data);
        }

        if (window.updateInboxPreview) {
            let partnerId;
            if (data.senderId === currentUserId)
                partnerId = data.receiverId;
            else
                partnerId = data.senderId;
            window.updateInboxPreview(partnerId, data.content, data.sentAt, data.senderId,data.type);
        }

    } catch (e) {
        // Có thể là ArrayBuffer của file, không phải JSON, ta bỏ qua ở đây
        // (Server sẽ xử lý ArrayBuffer và gửi lại JSON xác nhận)
        console.log('Nhận dữ liệu không phải JSON (có thể là file part).', e);
    }
};


// === 8. ĐÓNG VÀ MỞ CỬA SỔ CHAT BẰNG ICON ===
closeButton.addEventListener('click', () => {
    chatWindow.classList.add('d-none');
    chatIcon.classList.remove('d-none');
});

chatIcon.addEventListener('click', () => {
    if (floatingPartnerId) {
        chatWindow.classList.remove('d-none');
        chatIcon.classList.add('d-none');
        loadFloatingChatHistory(floatingPartnerId);
    } else {
        window.location.href = '/User/Inbox';
    }
});


// === 9. LOGIC KHI LOAD TRANG (Kiểm tra LocalStorage) ===
document.addEventListener('DOMContentLoaded', () => {
    const savedPartnerId = localStorage.getItem('floatingChatPartnerId');
    const savedPartnerName = localStorage.getItem('floatingChatPartnerName');

    if (currentUserId && savedPartnerId) {
        floatingPartnerId = parseInt(savedPartnerId);
        floatingChatPartnerName.textContent = `Trò chuyện với ${savedPartnerName}`;
        chatBubbleContainer.classList.remove('d-none');
    }

    if (window.location.pathname.includes('/User/Inbox')) {
        localStorage.removeItem('floatingChatPartnerId');
        localStorage.removeItem('floatingChatPartnerName');
        chatBubbleContainer.classList.add('d-none');
    }
});