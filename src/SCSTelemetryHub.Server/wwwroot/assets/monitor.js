import { displayUnits, renderConnection, setupLanguage, subscribe, write } from './dashboard-ui.js';

const { labels, language } = await setupLanguage();
const locale = language === 'nl' ? 'nl-NL' : 'en-US';
const decimal = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 });
const time = new Intl.DateTimeFormat(locale, { hour: '2-digit', minute: '2-digit', second: '2-digit' });
const fields = Object.fromEntries([...document.querySelectorAll('[id]')].map(element => [element.id, element]));

subscribe((snapshot, transport) => {
    renderConnection(fields.status, snapshot, transport, labels);
    const vehicle = snapshot?.connected ? snapshot.vehicle : null;
    const ats = snapshot?.connected && snapshot.game === 2;
    const { distanceFactor, speedUnit } = displayUnits(snapshot);
    document.documentElement.dataset.game = ats ? 'ats' : 'ets2';
    const values = {
        speed: [vehicle?.speedKph * distanceFactor, ' ' + speedUnit],
        rpm: [vehicle?.engineRpm, ' rpm'],
        gear: [vehicle?.gear, ''],
        fuel: [vehicle?.fuelPercent, '%'],
        steering: [vehicle?.steering * 100, '%'],
        throttle: [vehicle?.throttle * 100, '%'],
        brake: [vehicle?.brake * 100, '%']
    };
    for (const [key, [value, unit]] of Object.entries(values)) {
        write(fields[key], Number.isFinite(value) ? decimal.format(value) + unit : '—');
    }
    write(fields.left, vehicle ? labels[vehicle.leftIndicator ? 'on' : 'off'] : '—');
    write(fields.right, vehicle ? labels[vehicle.rightIndicator ? 'on' : 'off'] : '—');
    write(fields.transport, transport === 'websocket' ? 'WebSocket' : transport === 'rest' ? 'REST' : '—');
    const timestamp = snapshot?.connected ? Date.parse(snapshot.timestamp) : NaN;
    write(fields.updated, Number.isFinite(timestamp) ? labels.updated + ' ' + time.format(timestamp) : '');
});
