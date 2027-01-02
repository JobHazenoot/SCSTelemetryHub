import { activeJob, connectExample, hasJobConfiguration, missing } from './example-dashboard.js';
import { write } from './dashboard-ui.js';
import { mountPanels } from './telemetry-panels.js';
import { mountSignals, renderDrivingPanel, renderSignals } from './driving-panel.js';

mountPanels();
mountSignals();

const view = document.body.dataset.view;
const groups = {
    'vehicle-readouts': [['plate'], ['odometer'], ['gear-count', 'gears']],
    'tank-readouts': [
        ...(!document.getElementById('fuel-meter') ? [['tank-fuel', 'fuel', 'level'], ['range']] : []),
        ['adblue', 'adblue', 'level'], ['consumption'], ['fuel-amount', 'fuelAmount']
    ],
    'trip-fuel-readouts': [['tank-fuel', 'fuel', 'level'], ['range']],
    'axle-readouts': [
        ['wheel-contact', 'wheelContact', 'steps'], ['lift-axle', 'liftAxle'], ['trailer-axle', 'trailerAxle']
    ],
    'system-readouts': [
        ['air', 'airPressure'], ['oil', 'oilPressure'], ['coolant', 'coolantTemp'], ['oil-temp', 'oilTemp'],
        ['brake-temp', 'brakeTemp'], ['battery'], ['backlight', 'backlight', 'level']
    ],
    'wear-readouts': [
        ['vehicle-wear-average', 'averageWear', 'wear-summary'],
        ['engine-wear', 'enginePart', 'wear'], ['transmission-wear', 'transmission', 'wear'],
        ['cabin-wear', 'cabin', 'wear'], ['chassis-wear', 'chassis', 'wear'], ['wheel-wear', 'wheels', 'wear']
    ],
    'route-readouts': [
        ['distance'], ['duration', 'travelTime'], ['arrival'], ['clock', 'gameTime'], ['rest']
    ],
    'job-readouts': [
        ['origin'], ...(view === 'trip' ? [['origin-company', 'departureCompany'], ['trip-damage', 'cargoDamage', 'damage']] : []),
        ['mass', 'cargoMass'], ['reward'], ['planned', 'plannedDistance'], ['deadline'],
        ['deadline-left', 'timeToDeliver']
    ],
    'bus-readouts': [
        ['bus-origin', 'origin'], ['bus-departure', 'busDeparture'], ['bus-arrival', 'busArrival'],
        ['bus-passengers', 'plannedPassengers'], ['bus-satisfaction', 'passengerSatisfaction', 'satisfaction'],
        ['bus-reward', 'reward'], ['bus-planned', 'plannedDistance']
    ],
    'trailer-readouts': [
        ['trailer-wear-average', 'averageWear', 'wear-summary'],
        ['trailer-body', 'bodywork', 'wear'], ['trailer-chassis', 'chassis', 'wear'], ['trailer-wheels', 'wheels', 'wear']
    ],
    'damage-readouts': [['damage', 'cargoDamage', 'damage']]
};

const vehicleWear = [
    ['engine-wear', 'engine'], ['transmission-wear', 'transmission'], ['cabin-wear', 'cabin'],
    ['chassis-wear', 'chassis'], ['wheel-wear', 'wheels']
];
const trailerWear = ['body', 'chassis', 'wheels'];
const validFraction = value => Number.isFinite(value) && value >= 0 && value <= 1;
const eventTypes = new Map([
    ['job.delivered', ['eventDelivered', 'revenue']],
    ['job.cancelled', ['eventCancelled', 'cancel.penalty']],
    ['bus_job.completed', ['eventBusCompleted', 'revenue']],
    ['player.fined', ['eventFine', 'fine.amount']],
    ['player.tollgate.paid', ['eventToll', 'pay.amount']],
    ['player.use.ferry', ['eventFerry', 'pay.amount']],
    ['player.use.train', ['eventTrain', 'pay.amount']]
]);

const metricIcons = {
    'tank-fuel': 'fuel', adblue: 'adblue', 'fuel-amount': 'fuel',
    air: 'air', oil: 'oil', coolant: 'temperature', battery: 'battery', 'engine-wear': 'engine'
};
const iconTerms = [];
const bars = new Map();
for (const [group, rows] of Object.entries(groups)) {
    const list = document.getElementById(group);
    if (!list) continue;
    for (const [key, label = key, kind] of rows) {
        const row = document.createElement('div');
        const term = document.createElement('dt');
        term.id = `label-${key}`;
        term.className = 'measure-label';
        if (metricIcons[key]) {
            const icon = document.createElement('span');
            icon.className = `overview-metric-icon signal-${metricIcons[key]}`;
            icon.setAttribute('aria-hidden', 'true');
            const caption = document.createElement('span');
            caption.className = 'sr-only';
            caption.dataset.text = label;
            term.append(icon, caption);
            iconTerms.push([term, label]);
        } else {
            term.dataset.text = label;
        }
        const details = document.createElement('dd');
        if (kind) row.dataset.kind = kind;
        const value = document.createElement('span');
        value.id = key;
        value.className = 'overview-value digits';
        value.textContent = missing;
        if (kind) {
            const bar = document.createElement('span');
            bar.className = 'overview-bar';
            bar.dataset.kind = kind;
            bar.setAttribute('role', 'meter');
            bar.setAttribute('aria-labelledby', term.id);
            bars.set(key, bar);
            details.className = 'overview-meter';
            details.append(bar);
        }
        details.append(value);
        row.append(term, details);
        list.append(row);
    }
}

let decimalFormat;

let eventSession;
let renderedEventSequence;

function eventDetail(id, attributes, labels, number) {
    switch (id) {
        case 'player.fined': {
            const offence = attributes['fine.offence'];
            if (typeof offence !== 'string' || !offence.trim()) return '';
            return Object.hasOwn(labels.fineOffences, offence) ? labels.fineOffences[offence] : offence;
        }
        case 'player.use.ferry': {
            const from = attributes['source.name'];
            const to = attributes['target.name'];
            return typeof from === 'string' && from.trim() && typeof to === 'string' && to.trim()
                ? `${from} → ${to}` : '';
        }
        case 'job.delivered':
        case 'bus_job.completed': {
            const xp = attributes['earned.xp'];
            const parts = [];
            if (Number.isFinite(xp)) parts.push(`${number(xp)}\u00a0XP`);
            const satisfaction = attributes['passenger.satisfaction'];
            if (id === 'bus_job.completed' && validFraction(satisfaction)) {
                parts.push(`${number(satisfaction * 100)}% ${labels.eventSatisfaction}`);
            }
            return parts.join(' · ');
        }
        default:
            return '';
    }
}

function renderEvents(fields, session, sequence, events, labels, number, money) {
    const list = fields['event-readouts'];
    if (!list) return;
    const available = Array.isArray(events) && Number.isSafeInteger(sequence);
    const latest = available ? sequence : null;
    if (eventSession === session && renderedEventSequence === latest) return;

    const open = eventSession === session
        ? new Set(Array.from(list.querySelectorAll('details[open]'), item => item.dataset.sequence))
        : new Set();
    eventSession = session;
    renderedEventSequence = latest;

    const recent = available ? events.slice(view === 'events' ? -10 : -3).reverse() : [];
    write(fields['event-sequence'], number(latest));
    const empty = fields['events-empty'];
    write(empty, labels[available ? 'noEvents' : 'noEventData']);
    empty.hidden = recent.length > 0;
    list.hidden = recent.length === 0;
    list.replaceChildren(...recent.map(event => {
        const [label, amountKey] = eventTypes.get(event.id) ?? [];
        const attributes = event.attributes ?? {};
        const item = document.createElement('li');
        const details = document.createElement('details');
        details.dataset.sequence = String(event.sequence);
        details.open = open.has(details.dataset.sequence);
        const summary = document.createElement('summary');
        const title = document.createElement('span');
        title.textContent = labels[label] ?? event.id;
        const detailText = eventDetail(event.id, attributes, labels, number);
        if (detailText) {
            const detail = document.createElement('span');
            detail.className = 'overview-event-detail';
            detail.textContent = ` · ${detailText}`;
            title.append(detail);
        }
        summary.append(title);
        if (Number.isFinite(attributes[amountKey])) {
            const amount = document.createElement('b');
            amount.textContent = money(attributes[amountKey]);
            summary.append(amount);
        }
        const data = document.createElement('pre');
        data.textContent = JSON.stringify(event, null, 2);
        details.append(summary, data);
        item.append(details);
        return item;
    }));
}

function formatApi(value, pad = 1) {
    return Number.isInteger(value) && value > 0
        ? `${value >>> 16}.${String(value & 0xffff).padStart(pad, '0')}` : missing;
}

await connectExample(({
    fields, labels, language, simulated, ats, vehicle, channels, configs, units, number, withUnit, distance, duration,
    game, gameVersion, sdk, sessionId, eventSequence, events, gameTime, routeActive, routeMeters, routeSeconds, speed, limit, speedUnit, money, set
}) => {
    renderEvents(fields, `${game}/${simulated}/${sessionId}`, eventSequence, events, labels, number, money);
    set('profile', ats ? 'ATS' : game === 1 ? 'ETS2' : '');
    if (view === 'events') return;
    if (!decimalFormat) {
        decimalFormat = new Intl.NumberFormat(language, { maximumFractionDigits: 1 });
        for (const [term, label] of iconTerms) term.title = labels[label];
        const clock = new Intl.DateTimeFormat(language, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
        const tick = () => write(fields['system-time'], clock.format(new Date()));
        if (fields['system-time']) {
            tick();
            setInterval(tick, 1000);
        }
    }
    const reading = (value, unit) => withUnit(value, unit, decimalFormat);
    const ratio = (value, max) => Number.isFinite(value) && max > 0 ? value / max : NaN;
    const meter = (key, value, max, text = missing) => {
        const bar = bars.get(key);
        if (!bar) return;
        const known = Number.isFinite(value) && Number.isFinite(max) && max > 0;
        const upper = known ? max : 100;
        const clamped = known ? Math.max(0, Math.min(upper, value)) : 0;
        bar.style.setProperty('--fill', `${clamped / upper * 100}%`);
        bar.toggleAttribute('data-missing', !known);
        bar.hidden = !known;
        if (known) {
            bar.setAttribute('aria-valuemin', '0');
            bar.setAttribute('aria-valuemax', String(upper));
            bar.setAttribute('aria-valuenow', String(clamped));
        } else {
            bar.removeAttribute('aria-valuenow');
        }
        bar.setAttribute('aria-valuetext', known ? text : labels.unknown);
        bar.title = known ? text : labels.unknown;
        set(key, text);
        fields[key].hidden = known && !['steps', 'satisfaction'].includes(bar.dataset.kind);
    };
    const percentage = (key, fraction) => meter(key, Number.isFinite(fraction) ? fraction * 100 : NaN, 100,
        Number.isFinite(fraction) ? `${number(fraction * 100, decimalFormat)}%` : missing);
    const renderWear = (summary, components) => {
        const values = components.map(([, value]) => value);
        const average = values.every(validFraction)
            ? values.reduce((total, value) => total + value, 0) / values.length : NaN;
        percentage(summary, average);
        for (const [key, value] of components) percentage(key, validFraction(value) ? value : NaN);
    };
    const temperature = value => Number.isFinite(value)
        ? withUnit(units.fahrenheit ? value * 1.8 + 32 : value, units.fahrenheit ? '°F' : '°C') : missing;
    const quantity = value => Number.isFinite(value)
        ? withUnit(units.gallons ? value / 3.785411784 : value, units.gallons ? 'gal' : 'L') : missing;
    const axleState = value => typeof value === 'boolean' ? labels[value ? 'on' : 'off'] : missing;
    const truck = configs.truck ?? {};
    const job = activeJob(configs);
    const jobData = job?.job ?? {};
    const coach = job?.type === 'coach';
    const stage = jobData['bus.stages.current'];
    const stageCount = jobData['bus.stages.count'];
    const busStageValue = key => Number.isInteger(stage) && stage >= 0 ? jobData[key]?.[stage] : undefined;
    const now = channels['game.time'];
    const trailer = channels['trailer.0.connected'] ?? channels['trailer.connected'];

    set('game-version', gameVersion || missing);
    if (fields['sdk-versions']) {
        const gameApi = formatApi(sdk?.gameVersion);
        fields['sdk-versions'].hidden = gameApi === missing;
        fields['sdk-versions'].title = labels.sdkVersionDetails
            .replace('{sdk}', sdk?.sdkRelease || missing)
            .replace('{plugin}', formatApi(sdk?.pluginApiVersion, 2))
            .replace('{negotiated}', formatApi(sdk?.apiVersion, 2))
            .replace('{expected}', formatApi(sdk?.expectedGameApiVersion));
        set('game-telemetry-api', gameApi);
    }
    const { brand, name } = truck;
    const vehicleName = brand && name && name.toLocaleLowerCase().startsWith(brand.toLocaleLowerCase())
        ? name : [brand, name].filter(Boolean).join(' ');
    set('vehicle-name', vehicleName || missing);
    set('plate', [truck['license.plate'], truck['license.plate.country']].filter(Boolean).join(' · ') || missing);
    const forward = truck['gears.forward'];
    const reverse = truck['gears.reverse'];
    set('gear-count', Number.isFinite(forward) || Number.isFinite(reverse) ? `${number(forward)} / ${number(reverse)}` : missing);
    set('odometer', distance(channels['truck.odometer']));

    percentage('tank-fuel', ratio(vehicle?.fuelPercent, 100));
    percentage('adblue', ratio(channels['truck.adblue'], truck['adblue.capacity']));
    const rawRange = channels['truck.fuel.range'];
    const range = Number.isFinite(rawRange) && rawRange >= 0 ? rawRange : NaN;
    const fuelConsumption = channels['truck.fuel.consumption.average'];
    if (fields.gauge) {
        renderDrivingPanel({ fields, labels, number, vehicle, channels, truck, game, speed, limit, speedUnit,
            distanceFactor: units.distanceFactor, range: distance(range) });
    } else {
        set('range', distance(range));
    }
    renderSignals(fields, channels, labels, number);
    const mpg = units.gallons && units.miles;
    set('consumption', Number.isFinite(fuelConsumption) && fuelConsumption >= 0
        ? withUnit(mpg ? 2.35214583 / fuelConsumption : fuelConsumption * 100, mpg ? 'mpg' : 'L/100 km') : missing);
    set('fuel-amount', quantity(channels['truck.fuel.amount']));
    const wheelCount = truck['wheels.count'];
    const contacts = Object.values(channels['truck.wheel.on_ground'] ?? {}).filter(value => typeof value === 'boolean');
    const touching = wheelCount > 0 && contacts.length === wheelCount ? contacts.filter(Boolean).length : NaN;
    meter('wheel-contact', touching, wheelCount, Number.isFinite(touching) ? `${number(touching)} / ${number(wheelCount)}` : missing);
    set('lift-axle', axleState(channels['truck.lift_axle.indicator']));
    set('trailer-axle', trailer === true ? axleState(channels['truck.trailer.lift_axle.indicator']) : missing);

    set('air', withUnit(channels['truck.brake.air.pressure'], 'psi'));
    set('oil', withUnit(channels['truck.oil.pressure'], 'psi'));
    set('coolant', temperature(channels['truck.water.temperature']));
    set('oil-temp', temperature(channels['truck.oil.temperature']));
    set('brake-temp', temperature(channels['truck.brake.temperature']));
    set('battery', reading(channels['truck.battery.voltage'], 'V'));
    percentage('backlight', channels['truck.dashboard.backlight']);
    renderWear('vehicle-wear-average', vehicleWear.map(([key, part]) =>
        [key, channels[`truck.wear.${part}`]]));

    const origin = coach ? busStageValue('source_stop.name') : jobData['source.city'];
    const destination = coach ? busStageValue('destination_stop.name') : jobData['destination.city'];
    set('route-destination', destination || (routeActive ? labels.activeRoute : missing));
    if (fields['destination-company']) {
        const company = !coach && jobData['destination.company'];
        fields['destination-company'].hidden = !company;
        set('destination-company', company || '');
    }
    set('distance', distance(routeMeters / 1000));
    set('duration', duration(routeSeconds / 60));
    set('arrival', routeActive && Number.isFinite(now) && Number.isFinite(routeSeconds)
        ? gameTime(now + Math.round(routeSeconds / 60)) : missing);
    set('clock', gameTime(now));
    const rest = channels['rest.stop'];
    set('rest', Number.isFinite(rest) ? duration(Math.max(0, rest)) : missing);

    if (fields['job-readouts']) {
        fields['job-readouts'].hidden = !job || coach;
        fields['bus-readouts'].hidden = !coach;
    }
    if (coach) {
        const multiStage = Number.isInteger(stageCount) && stageCount > 1 &&
            Number.isInteger(stage) && stage >= 0 && stage < stageCount;
        const stageLabel = `${labels.stage} ${number(stage + 1)} / ${number(stageCount)}`;
        set('job-name', multiStage ? `${labels.coach} · ${stageLabel}` : labels.coach);
        set('bus-origin', origin || missing);
        for (const [field, channel] of [
            ['bus-departure', 'source_stop.departure_time'],
            ['bus-arrival', 'destination_stop.arrival_time']
        ]) {
            const planned = busStageValue(channel + '.planned');
            const actual = busStageValue(channel + '.actual');
            const times = [];
            if (Number.isFinite(planned)) times.push(`${gameTime(planned)} ${labels.scheduledTime}`);
            if (Number.isFinite(actual)) times.push(`${gameTime(actual)} ${labels.actualTime}`);
            set(field, times.join(' · ') || missing);
        }
        const boarding = busStageValue('source_stop.entering_passengers.planned');
        const alighting = busStageValue('destination_stop.leaving_passengers.planned');
        const passengers = [];
        if (Number.isInteger(boarding) && boarding >= 0) passengers.push(`${number(boarding)} ${labels.boarding}`);
        if (Number.isInteger(alighting) && alighting >= 0) passengers.push(`${number(alighting)} ${labels.alighting}`);
        set('bus-passengers', passengers.join(' · ') || missing);
        const satisfaction = channels['bus_job.average_satisfaction'];
        percentage('bus-satisfaction', validFraction(satisfaction) ? satisfaction : NaN);
        set('bus-reward', money(jobData.income));
        set('bus-planned', distance(jobData['planned_distance.km']));
    } else {
        const cargo = simulated && jobData['cargo.id'] === 'steel_coils' ? labels.demoCargo : jobData.cargo;
        set('job-name', job ? cargo || labels[job.type] : hasJobConfiguration(configs) ? labels.noJob : missing);
        set('origin', origin || missing);
        if (fields['origin-company']) {
            fields['origin-company'].closest('dd').parentElement.hidden = !jobData['source.company'];
            set('origin-company', jobData['source.company'] || missing);
        }
        const mass = jobData['cargo.mass'];
        set('mass', Number.isFinite(mass)
            ? withUnit(units.pounds ? mass * 2.20462262 : mass, units.pounds ? 'lb' : 'kg') : missing);
        set('reward', money(jobData.income));
        set('planned', distance(jobData['planned_distance.km']));
    }
    renderWear('trailer-wear-average', trailerWear.map(part => [
        `trailer-${part}`, trailer === true
            ? channels[`trailer.0.wear.${part}`] ?? channels[`trailer.wear.${part}`] : NaN
    ]));
    const cargoDamage = channels['job.cargo.damage'];
    const damage = job?.type === 'freight' && validFraction(cargoDamage) ? cargoDamage : NaN;
    percentage('damage', damage);
    percentage('trip-damage', damage);
    if (fields['trip-damage']) fields['trip-damage'].closest('dd').parentElement.hidden = job?.type !== 'freight';
});
