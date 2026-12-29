import { renderConnection, setupLanguage, subscribe, write } from './dashboard-ui.js';

const fields = Object.fromEntries([...document.querySelectorAll('[id]')].map(element => [element.id, element]));
const { labels, language } = await setupLanguage();
const locale = language === 'nl' ? 'nl-NL' : 'en-US';
const integer = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 });
const oneDigit = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 });
const time = new Intl.DateTimeFormat(locale, { hour: '2-digit', minute: '2-digit', second: '2-digit' });
const clockTime = new Intl.DateTimeFormat(locale, { hour: '2-digit', minute: '2-digit', timeZone: 'UTC' });
const kmToMiles = 0.6213711922;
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

function formatted(value, unit, formatter = integer) {
    return Number.isFinite(value) ? formatter.format(value) + (unit ? ' ' + unit : '') : dash;
}

function duration(seconds) {
    if (!Number.isFinite(seconds) || seconds < 0) return dash;
    const minutes = Math.round(seconds / 60);
    const hours = Math.floor(minutes / 60);
    return hours > 0
        ? `${integer.format(hours)} ${labels.hours} ${integer.format(minutes % 60)} ${labels.minutes}`
        : `${integer.format(minutes)} ${labels.minutes}`;
}

function renderSignal(name, value, label = labels[name]) {
    const indicator = fields[name];
    const known = typeof value === 'boolean';
    indicator.dataset.known = String(known);
    indicator.dataset.on = String(value === true);
    const status = labels[known ? (value ? 'on' : 'off') : 'unknown'];
    const description = `${label} · ${status}`;
    if (indicator.title !== description) {
        indicator.title = description;
        indicator.setAttribute('aria-label', description);
    }
}

function render(snapshot, transport) {
    renderConnection(fields.status, snapshot, transport, labels);
    const game = snapshot?.connected ? snapshot.game : 0;
    const ats = game === 2;
    document.documentElement.dataset.game = ats ? 'ats' : 'ets2';
    const vehicle = game ? snapshot.vehicle : null;
    const channels = vehicle ? snapshot.sdk?.channels ?? {} : {};
    const configs = vehicle ? snapshot.sdk?.configurations ?? {} : {};
    const factor = ats ? kmToMiles : 1;
    const speedUnit = ats ? 'mph' : 'km/h';
    const distanceUnit = ats ? 'mi' : 'km';
    fields['session-hint'].hidden = snapshot?.connected === true;
    write(fields.profile, ats ? 'ATS' : game === 1 ? 'ETS2' : '');

    const speed = Number.isFinite(vehicle?.speedKph) ? Math.abs(vehicle.speedKph) * factor : NaN;
    const rawLimit = channels['truck.navigation.speed.limit'];
    const speedLimit = rawLimit > 0 ? rawLimit * 3.6 * factor : NaN;
    write(fields.speed, formatted(speed, ''));
    write(fields['speed-unit'], speedUnit);
    write(fields.limit, formatted(speedLimit, ''));
    write(fields['limit-unit'], speedUnit);
    fields.speed.dataset.over = String(speed > speedLimit + 1);

    const gear = channels['truck.displayed.gear'] ?? vehicle?.gear;
    write(fields.gear, gear === 0 ? 'N' : gear < 0 ? 'R' + integer.format(-gear) : formatted(gear, ''));
    fields.left.dataset.on = String(vehicle?.leftIndicator === true);
    fields.right.dataset.on = String(vehicle?.rightIndicator === true);
    const rpm = vehicle?.engineRpm;
    const rpmLimit = configs.truck?.['rpm.limit'];
    const maximumRpm = Number.isFinite(rpmLimit) && rpmLimit > 0 ? rpmLimit : 2500;
    const rpmRatio = Number.isFinite(rpm) ? Math.min(1, Math.max(0, rpm / maximumRpm)) : 0;
    fields.gauge.style.setProperty('--angle', `${260 * rpmRatio}deg`);
    fields.gauge.dataset.available = String(Number.isFinite(rpm));
    write(fields.rpm, formatted(rpm, 'rpm'));
    write(fields['rpm-limit'], integer.format(maximumRpm));

    const routeMeters = channels['truck.navigation.distance'];
    const routeSeconds = channels['truck.navigation.time'];
    const routed = routeMeters > 0 || routeSeconds > 0;
    const bus = configs.bus_job;
    const destination = configs.job?.['destination.city'] || configs.car_job?.['destination.city'] ||
        bus?.['destination_stop.name']?.[bus['bus.stages.current']];
    fields['destination-label'].hidden = !destination;
    write(fields.destination, destination || (routed ? labels.activeRoute : labels.noRoute));
    write(fields.distance, routed ? formatted(routeMeters / 1000 * factor, distanceUnit, oneDigit) : dash);
    write(fields.duration, routed ? duration(routeSeconds) : dash);
    const gameMinutes = channels['game.time'];
    write(fields.clock, Number.isFinite(gameMinutes)
        ? clockTime.format(new Date((gameMinutes % 1440) * 60_000)) : dash);
    const rest = channels['rest.stop'];
    write(fields.rest, Number.isFinite(rest) ? duration(Math.max(0, rest) * 60) : dash);

    const fuel = vehicle?.fuelPercent;
    const fuelPercent = Number.isFinite(fuel) ? integer.format(fuel) + '%' : dash;
    write(fields.fuel, fuelPercent);
    fields['fuel-meter'].value = Number.isFinite(fuel) ? fuel : 0;
    fields['fuel-meter'].setAttribute('aria-valuetext', fuelPercent === dash ? labels.unknown : fuelPercent);
    write(fields.range, formatted(channels['truck.fuel.range'] * factor, distanceUnit));
    const cruise = channels['truck.cruise_control'];
    renderSignal('cruise', Number.isFinite(cruise) ? cruise > 0 : null,
        cruise > 0 ? labels.cruise + ' ' + formatted(cruise * 3.6 * factor, speedUnit) : labels.cruise);
    renderSignal('lights', channels['truck.light.beam.low']);
    renderSignal('highBeam', channels['truck.light.beam.high']);
    renderSignal('parking', channels['truck.brake.parking']);
    renderSignal('engineBrake', channels['truck.brake.motor']);
    const retarder = channels['truck.brake.retarder'];
    renderSignal('retarder', Number.isFinite(retarder) ? retarder > 0 : null,
        retarder > 0 ? `${labels.retarder} ${integer.format(retarder)}` : labels.retarder);
    renderSignal('hazard', channels['truck.hazard.warning']);
    renderSignal('beacon', channels['truck.light.beacon']);
    renderSignal('differentialLock', channels['truck.differential_lock']);
    renderSignal('airWarning', channels['truck.brake.air.pressure.warning']);
    renderSignal('wipers', channels['truck.wipers']);
    const timestamp = snapshot?.connected ? Date.parse(snapshot.timestamp) : NaN;
    write(fields.updated, Number.isFinite(timestamp) ? labels.updated + ' ' + time.format(timestamp) : '');
}

render(null, 'connecting');
subscribe(render);
