window.BlockEditor = (function () {
    var data = {};
    var frame = null;

    function sample(key) {
        var fixed = {
            TITLE: "Đồng hành cùng sự phát triển của bạn",
            SUBTITLE: "Chúng tôi giúp doanh nghiệp vận hành rõ ràng hơn, từ khách hàng đến đội ngũ.",
            KICKER: "GIỚI THIỆU",
            DESC: "Một đoạn giới thiệu ngắn, dễ đọc, nói đúng việc công ty đang làm.",
            CTA_TEXT: "Liên hệ ngay",
            CTA_HREF: "#lien-he",
            ADDRESS: "Quận 1, TP. Hồ Chí Minh",
            PHONE: "0900 000 000",
            EMAIL: "hello@company.com",
            HOURS: "Thứ 2 – Thứ 6, 8:00–17:30"
        };
        if (fixed[key]) return fixed[key];
        if (/_IMAGE$|^IMAGE$|^BG_IMAGE$/.test(key)) return "";
        if (/_HREF$|_URL$/.test(key)) return "#";
        if (/_VALUE$/.test(key)) return "120+";
        if (/_LABEL$/.test(key)) return "Khách hàng";
        if (/_PRICE$/.test(key)) return "Liên hệ";
        if (/_ROLE$/.test(key)) return "Giám đốc";
        if (/_TAG$/.test(key)) return "Dịch vụ";
        if (/PERSON_.*_NAME$|CARD_.*_NAME$/.test(key)) return "Nguyễn An";
        if (/_NAME$/.test(key)) return "Gói cơ bản";
        if (/_CTA$/.test(key)) return "Chọn gói";
        if (/_NO$/.test(key)) return "01";
        if (/^ITEM_\d+$|^POINT_\d+$/.test(key)) return "Một ý ngắn, dễ nhớ.";
        if (/_QUOTE$/.test(key)) return "Làm việc rõ việc, đúng hạn và dễ trao đổi.";
        if (/_Q$/.test(key)) return "Doanh nghiệp nhỏ có dùng được không?";
        if (/_A$/.test(key)) return "Có. Chúng tôi bắt đầu từ nhu cầu thực tế, không bắt buộc gói lớn.";
        if (/_TITLE$/.test(key)) return "Tiêu đề mục";
        if (/_DESC$/.test(key)) return "Mô tả ngắn để khách hiểu bạn làm gì.";
        if (/_TEXT$/.test(key)) return "Xem thêm";
        return "Nội dung";
    }

    function keysIn(html) {
        var matches = html.match(/\{\{([A-Z0-9_]+)\}\}/g) || [];
        var keys = [];
        var seen = {};
        function add(key) {
            if (!seen[key]) { seen[key] = true; keys.push(key); }
        }
        matches.forEach(function (item) { add(item.replace(/[{}]/g, "")); });
        var backgrounds = html.match(/data-bg="([A-Z0-9_]+)"/g) || [];
        backgrounds.forEach(function (item) {
            var found = item.match(/data-bg="([A-Z0-9_]+)"/);
            if (found) add(found[1]);
        });
        return keys;
    }

    function isLong(key) {
        return /DESC$|QUOTE$|SUBTITLE$|_A$/.test(key);
    }

    function safeUrl(value) {
        var url = String(value || "").trim();
        if (!url || /[\s"'<>\\()]/.test(url) || url.indexOf("//") === 0) return "";
        if (/^(javascript|data|vbscript):/i.test(url)) return "";
        if (/^(https?:\/\/|\/(?!\/)|mailto:|tel:|#)/i.test(url)) return url;
        return "";
    }

    function fit() {
        if (!frame || !frame.contentDocument) return;
        var height = frame.contentDocument.body.scrollHeight;
        frame.style.height = Math.max(520, height + 8) + "px";
    }

    function upload(key, apply) {
        var picker = document.createElement("input");
        picker.type = "file";
        picker.accept = "image/jpeg,image/png,image/webp,image/gif";
        picker.onchange = function () {
            var file = picker.files && picker.files[0];
            if (!file) return;
            var body = new FormData();
            body.append("file", file);
            var token = document.querySelector('input[name="__RequestVerificationToken"]');
            fetch("/ContentFragments/UploadImage", {
                method: "POST",
                headers: { "RequestVerificationToken": token ? token.value : "" },
                body: body
            }).then(function (res) {
                if (!res.ok) throw new Error("upload");
                return res.json();
            }).then(function (payload) {
                data[key] = payload.url;
                apply(payload.url);
                fit();
            }).catch(function () {
                alert("Không tải được ảnh. Dùng JPG, PNG, WEBP hoặc GIF, tối đa 5MB.");
            });
        };
        picker.click();
    }

    function addUpload(doc, host, key, apply) {
        var button = doc.createElement("button");
        button.type = "button";
        button.className = "bw-upload";
        button.textContent = "Tải ảnh";
        button.addEventListener("click", function (event) {
            event.preventDefault();
            event.stopPropagation();
            upload(key, apply);
        });
        host.appendChild(button);
    }

    function field(doc, key) {
        var input = doc.createElement(isLong(key) ? "textarea" : "input");
        if (!isLong(key)) input.type = "text";
        input.className = "bw-inline";
        input.value = data[key] || "";
        input.addEventListener("click", function (event) { event.stopPropagation(); });
        input.addEventListener("mousedown", function (event) { event.stopPropagation(); });
        input.addEventListener("input", function () {
            data[key] = input.value;
            fit();
        });
        return input;
    }

    function decorate(doc) {
        doc.querySelectorAll("[data-bg]").forEach(function (el) {
            var key = el.getAttribute("data-bg");
            var background = safeUrl(data[key]);
            if (background) el.style.backgroundImage = "url('" + background + "')";
            addUpload(doc, el.parentElement || el, key, function (url) {
                var safe = safeUrl(url);
                if (safe) el.style.backgroundImage = "url('" + safe + "')";
            });
        });

        doc.querySelectorAll("img").forEach(function (img) {
            var src = img.getAttribute("src") || "";
            var match = src.match(/^\{\{([A-Z0-9_]+)\}\}$/);
            if (!match) return;
            var key = match[1];
            img.src = safeUrl(data[key]) || "data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7";
            var host = img.closest(".bw-media, .bw-logo, .bw-person, .bw-card, .bw-project, .bw-quote") || img.parentElement;
            host.classList.add("bw-has-upload");
            addUpload(doc, host, key, function (url) { img.src = safeUrl(url) || img.src; });
        });

        doc.querySelectorAll("a[href]").forEach(function (anchor) {
            var href = anchor.getAttribute("href") || "";
            var match = href.match(/^\{\{([A-Z0-9_]+)\}\}$/);
            var key = match ? match[1] : null;
            var url = key ? (data[key] || "#") : href;

            // Keep the real URL off the live href so clicks never leave the preview.
            anchor.setAttribute("data-edit-href", url);
            anchor.setAttribute("href", "#");
            anchor.addEventListener("click", function (event) {
                event.preventDefault();
                event.stopPropagation();
            });

            if (!key) return;

            var label = doc.createElement("label");
            label.className = "bw-link-edit";
            label.appendChild(doc.createTextNode("Liên kết"));
            var input = doc.createElement("input");
            input.type = "text";
            input.value = url;
            input.addEventListener("click", function (event) { event.stopPropagation(); });
            input.addEventListener("mousedown", function (event) { event.stopPropagation(); });
            input.addEventListener("input", function () {
                data[key] = input.value;
                anchor.setAttribute("data-edit-href", input.value || "#");
            });
            label.appendChild(input);
            anchor.insertAdjacentElement("afterend", label);
        });

        // Capture-phase guard: no link inside the preview may navigate the iframe.
        doc.addEventListener("click", function (event) {
            var link = event.target && event.target.closest && event.target.closest("a");
            if (!link) return;
            event.preventDefault();
            event.stopPropagation();
        }, true);

        var walker = doc.createTreeWalker(doc.body, NodeFilter.SHOW_TEXT);
        var nodes = [];
        while (walker.nextNode()) nodes.push(walker.currentNode);
        nodes.forEach(function (node) {
            var match = (node.nodeValue || "").match(/^\s*\{\{([A-Z0-9_]+)\}\}\s*$/);
            if (!match) return;
            node.parentNode.replaceChild(field(doc, match[1]), node);
        });
        fit();
    }

    function mount(targetFrame, html, css, initial) {
        frame = targetFrame;
        data = {};
        keysIn(html).forEach(function (key) {
            if (initial && Object.prototype.hasOwnProperty.call(initial, key)) data[key] = initial[key] || "";
            else data[key] = sample(key);
        });
        var style = "<link rel=\"stylesheet\" href=\"/css/blocks.css\">" +
            (css ? "<style>" + css + "</style>" : "") +
            "<style>.bw-inline{font:inherit;color:inherit;background:transparent;border:1px dashed rgba(232,93,58,.55);border-radius:8px;width:100%;padding:4px 8px;box-sizing:border-box;resize:vertical}.bw-hero .bw-inline,.bw-cta .bw-inline,.bw-stats .bw-inline{border-color:rgba(255,255,255,.55)}.bw-upload{position:absolute;top:12px;right:12px;z-index:5;border:0;border-radius:999px;background:#e85d3a;color:#fff;padding:6px 12px;cursor:pointer;font-weight:700}.bw-has-upload,.bw-hero,.bw-logo{position:relative}.bw-link-edit{display:flex;gap:8px;align-items:center;margin-top:8px;font-size:12px}.bw-link-edit input{flex:1;border:1px solid #cbd5e1;border-radius:8px;padding:6px 8px}</style>";
        frame.onload = function () { decorate(frame.contentDocument); };
        frame.srcdoc = "<!DOCTYPE html><html><head><meta charset=\"utf-8\">" + style + "</head><body style=\"margin:0\">" + html + "</body></html>";
    }

    return {
        mount: mount,
        collect: function () { return data; }
    };
})();
