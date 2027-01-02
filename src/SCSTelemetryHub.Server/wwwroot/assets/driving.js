import { displayUnits, renderConnection, setupLanguage, subscribe, write } from './dashboard-ui.js';
import { mountPanels } from './telemetry-panels.js';
import { mountSignals, renderDrivingPanel, renderSignals } from './driving-panel.js';

mountPanels();
mountSignals();
const fields = Object.fromEntries([...document.querySelectorAll('[id]')].map(element => [element.id, element]));
const { labels, language } = await setupLanguage();
const locale = language === 'nl' ? 'nl-NL' : 'en-US';
const integer = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 });
const time = new Intl.DateTimeFormat(locale, { hour: '2-digit', minute: '2-digit', second: '2-digit' });
const clockTime = new Intl.DateTimeFormat(locale, { hour: '2-digit', minute: '2-digit', timeZone: 'UTC' });
const dash = '—';

const viewButton = fields['view-mode'];
const dashboard = document.documentElement;
const canUseFullScreen = document.fullscreenEnabled && typeof dashboard.requestFullscreen === 'function';

function setExpanded(expanded) {
    document.body.classList.toggle('driving-expanded', expanded);
    write(viewButton, expanded ? labels.compactView : labels[canUseFullScreen ? 'fullScreen' : 'expandView']);
}

viewButton.addEventListener('click', async () => {
    if (document.fullscreenElement === dashboard) {
        await document.exitFullscreen();
        return;
    }

    const expanded = !document.body.classList.contains('driving-expanded');
    setExpanded(expanded);
    if (expanded && canUseFullScreen) {
        try {
            await dashboard.requestFullscreen();
        } catch {
            // Keep the expanded layout when the browser denies native full screen.
        }
    }
});
document.addEventListener('fullscreenchange', () => setExpanded(document.fullscreenElement === dashboard));
document.addEventListener('keydown', event => {
    if (event.key === 'Escape' && !document.fullscreenElement) setExpanded(false);
});
setExpanded(false);
viewButton.hidden = false;

function formatted(value, unit) {
    return Number.isFinite(value) ? integer.format(value) + (unit ? ' ' + unit : '') : dash;
}

function duration(seconds) {
    if (!Number.isFinite(seconds) || seconds < 0) return dash;
    const minutes = Math.round(seconds / 60);
    const hours = Math.floor(minutes / 60);
    return hours > 0
        ? `${integer.format(hours)} ${labels.hours} ${integer.format(minutes % 60)} ${labels.minutes}`
        : `${integer.format(minutes)} ${labels.minutes}`;
}

function render(snapshot, transport) {
    renderConnection(fields.status, snapshot, transport, labels);
    const game = snapshot?.connected ? snapshot.game : 0;
    const ats = game === 2;
    document.documentElement.dataset.game = ats ? 'ats' : 'ets2';
    const vehicle = game ? snapshot.vehicle : null;
    const channels = vehicle ? snapshot.sdk?.channels ?? {} : {};
    const configs = vehicle ? snapshot.sdk?.configurations ?? {} : {};
    const { distanceFactor: factor, speedUnit, distanceUnit } = displayUnits(snapshot);
    fields['session-hint'].hidden = snapshot?.connected === true;
    const speed = Number.isFinite(vehicle?.speedKph) ? Math.abs(vehicle.speedKph) * factor : NaN;
    const rawLimit = channels['truck.navigation.speed.limit'];
    const number = value => formatted(value, '');
    const truck = configs.truck ?? {};
    const range = channels['truck.fuel.range'];
    renderDrivingPanel({
        fields, labels, number, vehicle, channels, truck,
        game, speed, speedUnit, limit: Number.isFinite(rawLimit) && rawLimit > 0 ? rawLimit * 3.6 * factor : NaN,
        distanceFactor: factor, range: Number.isFinite(range) && range >= 0 ? formatted(range * factor, distanceUnit) : dash
    });
    renderSignals(fields, channels, labels, number);

    const routeMeters = channels['truck.navigation.distance'];
    const routeSeconds = channels['truck.navigation.time'];
    const routed = Number.isFinite(routeMeters) && routeMeters > 0 || Number.isFinite(routeSeconds) && routeSeconds > 0;
    const bus = configs.bus_job;
    const destination = configs.job?.['destination.city'] || configs.car_job?.['destination.city'] ||
        bus?.['destination_stop.name']?.[bus['bus.stages.current']];
    fields['destination-label'].hidden = !destination;
    write(fields.destination, destination || (routed ? labels.activeRoute : dash));
    write(fields.distance, Number.isFinite(routeMeters) && routeMeters >= 0 ? formatted(routeMeters / 1000 * factor, distanceUnit) : dash);
    write(fields.duration, duration(routeSeconds));
    const gameMinutes = channels['game.time'];
    write(fields.clock, Number.isFinite(gameMinutes)
        ? clockTime.format(new Date((gameMinutes % 1440) * 60_000)) : dash);
    const rest = channels['rest.stop'];
    write(fields.rest, Number.isFinite(rest) ? duration(Math.max(0, rest) * 60) : dash);

    const timestamp = snapshot?.connected ? Date.parse(snapshot.timestamp) : NaN;
    write(fields.updated, Number.isFinite(timestamp) ? labels.updated + ' ' + time.format(timestamp) : '');
}

render(null, 'connecting');
subscribe(render);
