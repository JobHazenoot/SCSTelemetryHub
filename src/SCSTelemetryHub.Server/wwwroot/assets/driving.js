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

function chip(name, value) {
    fields[name].dataset.known = String(typeof value === 'boolean');
    fields[name].dataset.on = String(value === true);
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
    const maximumSpeed = ats ? 90 : 140;
    fields.gauge.style.setProperty('--angle', `${260 * Math.min(1, (speed || 0) / maximumSpeed)}deg`);

    const gear = channels['truck.displayed.gear'] ?? vehicle?.gear;
    write(fields.gear, gear === 0 ? 'N' : gear < 0 ? 'R' + integer.format(-gear) : formatted(gear, ''));
    fields.left.dataset.on = String(vehicle?.leftIndicator === true);
    fields.right.dataset.on = String(vehicle?.rightIndicator === true);
    write(fields.rpm, formatted(vehicle?.engineRpm, 'rpm'));
    const rpmLimit = configs.truck?.['rpm.limit'];
    fields['rpm-meter'].max = rpmLimit > 0 ? rpmLimit : 2500;
    fields['rpm-meter'].value = vehicle?.engineRpm ?? 0;

    const routeMeters = channels['truck.navigation.distance'];
    const routeSeconds = channels['truck.navigation.time'];
    const routed = routeMeters > 0 || routeSeconds > 0;
    const destination = (configs.job?.['destination.city'] || configs.car_job?.['destination.city']) ?? '';
    fields['destination-label'].hidden = !destination;
    write(fields.destination, destination || (routed ? labels.activeRoute : labels.noRoute));
    write(fields.distance, routed ? formatted(routeMeters / 1000 * factor, distanceUnit, oneDigit) : dash);
    write(fields.duration, routed ? duration(routeSeconds) : dash);
    const gameMinutes = channels['game.time'];
    write(fields.clock, Number.isFinite(gameMinutes)
        ? clockTime.format(new Date((gameMinutes % 1440) * 60_000)) : dash);

    write(fields.fuel, Number.isFinite(vehicle?.fuelPercent) ? integer.format(vehicle.fuelPercent) + '%' : dash);
    fields['fuel-meter'].value = vehicle?.fuelPercent ?? 0;
    write(fields.range, formatted(channels['truck.fuel.range'] * factor, distanceUnit));
    const cruise = channels['truck.cruise_control'];
    chip('cruise', Number.isFinite(cruise) ? cruise > 0 : null);
    write(fields.cruise, cruise > 0 ? labels.cruise + ' ' + formatted(cruise * 3.6 * factor, speedUnit) : labels.cruise);
    chip('lights', channels['truck.light.beam.low']);
    chip('parking', channels['truck.brake.parking']);
    const timestamp = snapshot?.connected ? Date.parse(snapshot.timestamp) : NaN;
    write(fields.updated, Number.isFinite(timestamp) ? labels.updated + ' ' + time.format(timestamp) : '');
}

render(null, 'connecting');
subscribe(render);
