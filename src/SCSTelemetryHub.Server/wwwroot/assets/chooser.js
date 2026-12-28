import { renderConnection, setupLanguage, subscribe, write } from './dashboard-ui.js';
import { qrcode } from './vendor/qrcode-generator.mjs';

const { labels, language } = await setupLanguage();
for (const preview of document.querySelectorAll('[data-preview]')) {
    preview.src = `/assets/previews/${preview.dataset.preview}.${language}.webp`;
}
const status = document.getElementById('status');
subscribe((snapshot, transport) => renderConnection(status, snapshot, transport, labels));

const share = document.getElementById('share');
const message = document.getElementById('share-message');
const addressBlock = document.getElementById('share-address');
const addresses = document.getElementById('addresses');
const link = document.getElementById('share-url');
const image = document.getElementById('share-qr');
let loading = false;

function showAddress() {
    const url = addresses.value;
    const qr = qrcode(0, 'M');
    qr.addData(url);
    qr.make();
    image.src = qr.createDataURL(5);
    image.alt = labels.qr;
    link.href = url;
    write(link, url);
}

addresses.addEventListener('change', showAddress);
share.addEventListener('toggle', async () => {
    if (!share.open || loading) return;
    loading = true;
    addressBlock.hidden = true;
    write(message, labels.checking);
    try {
        let urls;
        if (['localhost', '127.0.0.1', '[::1]'].includes(location.hostname)) {
            const response = await fetch('/api/v1/dashboard-addresses', { signal: AbortSignal.timeout(2000) });
            if (!response.ok) throw new Error('Addresses unavailable');
            urls = await response.json();
        } else {
            urls = [new URL('/dashboards.html', location.origin).href];
        }
        addresses.replaceChildren(...urls.map(url => new Option(new URL(url).host, url)));
        if (urls.length) showAddress();
        addressBlock.hidden = !urls.length;
        write(message, urls.length ? labels.shareHint : labels.shareUnavailable);
    } catch {
        write(message, labels.shareError);
    } finally {
        loading = false;
    }
});
