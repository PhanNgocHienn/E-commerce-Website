document.addEventListener('DOMContentLoaded', function () {
    const searchInput = document.getElementById('searchInput');
    const searchResults = document.getElementById('searchResults');
    let searchTimeout;

    if (!searchInput || !searchResults) {
        return;
    }

    searchInput.addEventListener('input', function () {
        const searchTerm = this.value;

        clearTimeout(searchTimeout);

        if (searchTerm.length < 2) {
            searchResults.style.display = 'none';
            return;
        }

        searchTimeout = setTimeout(() => {
            fetch(`/Home/Search?term=${encodeURIComponent(searchTerm)}`)
                .then(response => response.json())
                .then(data => {
                    searchResults.innerHTML = '';
                    if (data && data.length > 0) {
                        const list = document.createElement('ul');
                        list.className = 'list-group list-group-flush';

                        data.forEach(item => {
                            const listItem = document.createElement('li');
                        
                            listItem.className = 'list-group-item d-flex justify-content-between align-items-center';


                            const link = document.createElement('a');
                            link.href = `/Home/Details/${item.id}`;
                            link.className = 'text-decoration-none text-dark d-flex align-items-center';

                            const img = document.createElement('img');
                            img.src = item.imageUrl ? item.imageUrl : '/images/placeholder.png';
                            img.className = 'me-3 rounded';
                            img.style.width = '50px';
                            img.style.height = '50px';
                            img.style.objectFit = 'cover';

                            const textDiv = document.createElement('div');
                            const nameP = document.createElement('p');
                            nameP.className = 'mb-0 fw-bold';
                            nameP.textContent = item.name;

                            const categoryP = document.createElement('p');
                            categoryP.className = 'mb-1 text-muted small';
                            categoryP.textContent = `Danh mục: ${item.categoryName || 'N/A'}`;

                            const priceP = document.createElement('p');
                            priceP.className = 'mb-0 text-danger';
                            priceP.textContent = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' }).format(item.price);

                            textDiv.appendChild(nameP);
                            textDiv.appendChild(categoryP);
                            textDiv.appendChild(priceP);

                            link.appendChild(img);
                            link.appendChild(textDiv);

                            const addToCartBtn = document.createElement('button');
                            addToCartBtn.className = 'btn btn-sm btn-outline-success ms-auto flex-shrink-0';
                            addToCartBtn.innerHTML = '<i class="bi bi-cart-plus"></i>';
                            addToCartBtn.dataset.productId = item.id;

                            addToCartBtn.addEventListener('click', function (event) {
                                event.preventDefault();

                                if (typeof isUserAuthenticated === 'undefined' || !isUserAuthenticated) {
                                    window.location.href = '/Account/Login';
                                    return;
                                }

                                const productId = this.dataset.productId;

                                fetch('/Cart/AddToCart', {
                                    method: 'POST',
                                    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
                                    body: `productId=${productId}&quantity=1`
                                })
                                    .then(response => {
                                        if (response.ok) {
                                            this.innerHTML = '<i class="bi bi-check-lg"></i>';
                                            this.classList.replace('btn-outline-success', 'btn-success');
                                            this.disabled = true;
                                            setTimeout(() => {
                                                this.innerHTML = '<i class="bi bi-cart-plus"></i>';
                                                this.classList.replace('btn-success', 'btn-outline-success');
                                                this.disabled = false;
                                            }, 2000);
                                        } else {
                                            window.location.href = '/Account/Login';
                                        }
                                    })
                                    .catch(error => console.error('Lỗi khi thêm vào giỏ hàng:', error));
                            });
                           

                            listItem.appendChild(link);
                            listItem.appendChild(addToCartBtn); 
                            list.appendChild(listItem);
                        });

                        searchResults.appendChild(list);
                        searchResults.style.display = 'block';
                    } else {
                        searchResults.style.display = 'none';
                    }
                })
                .catch(error => {
                    console.error('Lỗi khi tìm kiếm:', error);
                    searchResults.innerHTML = `<div class="p-2 text-danger">Có lỗi xảy ra khi tìm kiếm.</div>`;
                    searchResults.style.display = 'block';
                });
        }, 300);
    });

    document.addEventListener('click', function (event) {
        if (!searchResults.contains(event.target) && !searchInput.contains(event.target)) {
            searchResults.style.display = 'none';
        }
    });
});




//AI
document.addEventListener('DOMContentLoaded', function () {
    const toggleBtn = document.getElementById('ai-chat-toggle-btn');
    const chatWindow = document.getElementById('ai-chat-window');
    const closeBtn = document.getElementById('ai-chat-close-btn');
    const chatForm = document.getElementById('ai-chat-form');
    const chatInput = document.getElementById('ai-chat-input');
    const chatBody = document.getElementById('ai-chat-body');

    if (!toggleBtn) return;

    toggleBtn.addEventListener('click', () => {
        chatWindow.style.display = chatWindow.style.display === 'none' ? 'flex' : 'none';
    });

    closeBtn.addEventListener('click', () => {
        chatWindow.style.display = 'none';
    });

    chatForm.addEventListener('submit', function (e) {
        e.preventDefault();
        const prompt = chatInput.value.trim();
        if (!prompt) return;

        addMessageToChat(prompt, 'user');
        chatInput.value = '';
        showTypingIndicator();

        fetch('/Home/AskAI', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ prompt: prompt })
        })
            .then(response => response.json())
            .then(data => {
                removeTypingIndicator();
                if (data.success) {
                
                    if (data.functionResult) {
                
                        addMessageToChat(data.functionResult, 'bot');
                    } else if (data.response) {
               
                        addMessageToChat(data.response, 'bot');
                    }
                } else {
                    addMessageToChat('Xin lỗi, đã có lỗi xảy ra. ' + (data.response || ''), 'bot');
                }
            })
            .catch(error => {
                removeTypingIndicator();
                console.error('Error:', error);
                addMessageToChat('Lỗi kết nối. Vui lòng kiểm tra lại.', 'bot');
            });
    });

    function addMessageToChat(text, sender) {
        const messageDiv = document.createElement('div');
        messageDiv.className = `ai-chat-message ${sender}`;
        messageDiv.innerHTML = text; 
        chatBody.appendChild(messageDiv);
        chatBody.scrollTop = chatBody.scrollHeight; 
    }

    function showTypingIndicator() {
        const indicatorDiv = document.createElement('div');
        indicatorDiv.className = 'ai-chat-message bot typing-indicator';
        indicatorDiv.id = 'typing-indicator';
        indicatorDiv.innerHTML = '<span></span><span></span><span></span>';
        chatBody.appendChild(indicatorDiv);
        chatBody.scrollTop = chatBody.scrollHeight;
    }

    function removeTypingIndicator() {
        const indicator = document.getElementById('typing-indicator');
        if (indicator) {
            indicator.remove();
        }
    }
});
