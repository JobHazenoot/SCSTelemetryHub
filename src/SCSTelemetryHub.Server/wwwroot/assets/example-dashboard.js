import { displayUnits, renderConnection, setupLanguage, subscribe, write } from './dashboard-ui.js';

export const missing = '—';

export function activeJob(configs) {
    for (const [type, key] of [['freight', 'job'], ['car', 'car_job'], ['coach', 'bus_job']]) {
        const job = configs[key];
        if (job && Object.keys(job).length > 0) return { type, job };
    }
    return null;
}

export async function connectExample(render) {
    const fields = Object.fromEntries([...document.querySelectorAll('[id]')].map(element => [element.id, element]));
    const { labels, language } = await setupLanguage();
    const locale = language === 'nl' ? 'nl-NL' : 'en-US';
    const decimals = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 });
    const whole = new Intl.NumberFormat(locale, { maximumFractionDigits: 0 });
    const clock = new Intl.DateTimeFormat(locale, { timeZone: 'UTC', hour: '2-digit', minute: '2-digit' });
    const currencies = Object.fromEntries(['EUR', 'USD'].map(currency => [
        currency, new Intl.NumberFormat(locale, { style: 'currency', currency, maximumFractionDigits: 0 })
    ]));

    function show(snapshot, transport) {
        const game = snapshot?.connected ? snapshot.game : 0;
        const ats = game === 2;
        const units = displayUnits(snapshot);
        const { distanceFactor, speedUnit, distanceUnit } = units;
        const vehicle = snapshot?.connected ? snapshot.vehicle : null;
        const channels = vehicle ? snapshot.sdk?.channels ?? {} : {};
        const configs = vehicle ? snapshot.sdk?.configurations ?? {} : {};
        document.documentElement.dataset.game = ats ? 'ats' : 'ets2';
        renderConnection(fields.status, snapshot, transport, labels);

        const number = (value, formatter = whole) => Number.isFinite(value) ? formatter.format(value) : missing;
        const withUnit = (value, unit, formatter) => Number.isFinite(value) ? number(value, formatter) + ' ' + unit : missing;
        const distance = km => withUnit(km * distanceFactor, distanceUnit, decimals);
        const duration = minutes => {
            if (!Number.isFinite(minutes) || minutes < 0) return missing;
            const rounded = Math.round(minutes);
            const hours = Math.floor(rounded / 60);
            const remainder = rounded % 60;
            return hours ? `${number(hours)} ${labels.hours} ${number(remainder)} ${labels.minutes}`
                : `${number(remainder)} ${labels.minutes}`;
        };
        const gameTime = minutes => Number.isFinite(minutes)
            ? clock.format(new Date((minutes % 1440) * 60_000)) : missing;
        const routeMeters = channels['truck.navigation.distance'];
        const routeSeconds = channels['truck.navigation.time'];

        render({
            fields, labels, language, ats, vehicle, channels, configs, units, speedUnit, number, withUnit, distance, duration,
            game, gameVersion: snapshot?.connected ? snapshot.gameVersion : null,
            sessionId: snapshot?.sdk?.sessionStartedUnixMicroseconds,
            eventSequence: snapshot?.sdk?.eventSequence, events: snapshot?.sdk?.events,
            simulated: snapshot?.simulated === true,
            money: value => number(value, currencies[ats ? 'USD' : 'EUR']),
            gameTime, routeMeters, routeSeconds, routeActive: routeMeters > 0 || routeSeconds > 0,
            speed: Number.isFinite(vehicle?.speedKph) ? Math.abs(vehicle.speedKph) * distanceFactor : NaN,
            limit: channels['truck.navigation.speed.limit'] > 0
                ? channels['truck.navigation.speed.limit'] * 3.6 * distanceFactor : NaN,
            set: (key, value) => write(fields[key], value)
        });
    }

    show(null, 'connecting');
    subscribe(show);
}
