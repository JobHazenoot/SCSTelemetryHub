import { activeJob, connectExample, missing } from './example-dashboard.js';
import { write } from './dashboard-ui.js';
import { renderInstruments, renderSignal } from './instruments.js';

const groups = {
    'vehicle-readouts': [['plate'], ['odometer'], ['gear-count', 'gears']],
    'tank-readouts': [
        ['fuel', 'fuel', 'level'], ['adblue', 'adblue', 'level'], ['range'], ['consumption'], ['fuel-amount', 'fuelAmount']
    ],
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
        ['origin'], ['mass', 'cargoMass'], ['reward'], ['planned', 'plannedDistance'], ['deadline'],
        ['deadline-left', 'timeToDeliver']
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
    ['player.fined', ['eventFine', 'fine.amount']],
    ['player.tollgate.paid', ['eventToll', 'pay.amount']],
    ['player.use.ferry', ['eventFerry', 'pay.amount']],
    ['player.use.train', ['eventTrain', 'pay.amount']]
]);

const signals = [
    ['enginePart', 'truck.engine.enabled', 'engine'],
    ['electric', 'truck.electric.enabled', 'electric'],
    ['lights', 'truck.light.beam.low', 'low-beam'],
    ['highBeam', 'truck.light.beam.high', 'high-beam'],
    ['parking', 'truck.brake.parking', 'parking'],
    ['engineBrake', 'truck.brake.motor', 'engine-brake'],
    ['retarder', 'truck.brake.retarder', 'retarder'],
    ['hazard', 'truck.hazard.warning', 'hazard'],
    ['beacon', 'truck.light.beacon', 'beacon'],
    ['differentialLock', 'truck.differential_lock', 'differential'],
    ['wipers', 'truck.wipers', 'wipers'],
    ['airWarning', 'truck.brake.air.pressure.warning', 'air'],
    ['fuelWarning', 'truck.fuel.warning', 'fuel'],
    ['adblueWarning', 'truck.adblue.warning', 'adblue'],
    ['oilWarning', 'truck.oil.pressure.warning', 'oil'],
    ['temperatureWarning', 'truck.water.temperature.warning', 'temperature'],
    ['batteryWarning', 'truck.battery.voltage.warning', 'battery']
];

const metricIcons = {
    fuel: 'fuel', adblue: 'adblue', 'fuel-amount': 'fuel',
    air: 'air', oil: 'oil', coolant: 'temperature', battery: 'battery', 'engine-wear': 'engine'
};
const iconTerms = [];
const bars = new Map();
for (const [group, rows] of Object.entries(groups)) {
    const list = document.getElementById(group);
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

const signalList = document.getElementById('signal-readouts');
for (const [key, , icon] of signals) {
    const item = document.createElement('li');
    const indicator = document.createElement('span');
    indicator.id = `signal-${key}`;
    indicator.className = `signal-icon signal-${icon}`;
    indicator.setAttribute('role', 'img');
    item.append(indicator);
    signalList.append(item);
}

let decimalFormat;
const fuelReadings = new Map();
const vehicleIdentity = ['id', 'license.plate'];
let fuelSource;
let fuelSession;
let fuelVehicle = {};

function refreshFuelSource(game, simulated, vehicle, sessionId, truck) {
    const source = vehicle ? `${game}/${simulated}` : null;
    const changedVehicle = vehicleIdentity.some(key => truck[key] && fuelVehicle[key] && truck[key] !== fuelVehicle[key]);
    if (source !== fuelSource || (sessionId && fuelSession && sessionId !== fuelSession) ||
        changedVehicle) {
        fuelReadings.clear();
        fuelSession = undefined;
        fuelVehicle = {};
    }
    fuelSource = source;
    if (sessionId) fuelSession = sessionId;
    for (const key of vehicleIdentity) {
        if (truck[key]) fuelVehicle[key] = truck[key];
    }
}

function stableFuelReading(key, value, valid) {
    const now = performance.now();
    if (valid) {
        fuelReadings.set(key, { value, at: now });
        return value;
    }
    const last = fuelReadings.get(key);
    return last && now - last.at < 8000 ? last.value : NaN;
}

let eventSession;
let renderedEventSequence;

function renderEvents(fields, session, sequence, events, labels, number, money) {
    const available = Array.isArray(events) && Number.isSafeInteger(sequence);
    const latest = available ? sequence : null;
    if (eventSession === session && renderedEventSequence === latest) return;

    const list = fields['event-readouts'];
    const open = eventSession === session
        ? new Set(Array.from(list.querySelectorAll('details[open]'), item => item.dataset.sequence))
        : new Set();
    eventSession = session;
    renderedEventSequence = latest;

    const recent = available ? events.slice(-3).reverse() : [];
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
        summary.textContent = labels[label] ?? event.id;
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

await connectExample(({
    fields, labels, language, simulated, ats, vehicle, channels, configs, units, number, withUnit, distance, duration,
    game, gameVersion, sessionId, eventSequence, events, gameTime, routeActive, routeMeters, routeSeconds, speed, limit, speedUnit, money, set
}) => {
    renderEvents(fields, `${game}/${simulated}/${sessionId}`, eventSequence, events, labels, number, money);
    if (!decimalFormat) {
        decimalFormat = new Intl.NumberFormat(language, { maximumFractionDigits: 1 });
        for (const [term, label] of iconTerms) term.title = labels[label];
        const clock = new Intl.DateTimeFormat(language, { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
        const tick = () => write(fields['system-time'], clock.format(new Date()));
        tick();
        setInterval(tick, 1000);
    }
    const reading = (value, unit) => withUnit(value, unit, decimalFormat);
    const ratio = (value, max) => Number.isFinite(value) && max > 0 ? value / max : NaN;
    const meter = (key, value, max, text = missing) => {
        const bar = bars.get(key);
        const known = Number.isFinite(value) && Number.isFinite(max) && max > 0;
        const upper = known ? max : 100;
        const clamped = known ? Math.max(0, Math.min(upper, value)) : 0;
        bar.style.setProperty('--fill', `${clamped / upper * 100}%`);
        bar.toggleAttribute('data-missing', !known);
        bar.setAttribute('aria-valuemin', '0');
        bar.setAttribute('aria-valuemax', String(upper));
        bar.setAttribute('aria-valuenow', String(clamped));
        bar.setAttribute('aria-valuetext', known ? text : labels.unknown);
        bar.title = known ? text : labels.unknown;
        set(key, text);
        fields[key].hidden = known && bar.dataset.kind !== 'steps';
    };
    const percentage = (key, fraction) => meter(key, fraction * 100, 100,
        Number.isFinite(fraction) ? `${number(fraction * 100, decimalFormat)}%` : missing);
    const renderWear = (summary, components) => {
        const values = components.map(([, value]) => value);
        const average = values.every(validFraction)
            ? values.reduce((total, value) => total + value, 0) / values.length : NaN;
        percentage(summary, average);
        for (const [key, value] of components) percentage(key, validFraction(value) ? value : NaN);
    };
    const temperature = value => withUnit(units.fahrenheit ? value * 1.8 + 32 : value, units.fahrenheit ? '°F' : '°C');
    const quantity = value => reading(units.gallons ? value / 3.785411784 : value, units.gallons ? 'gal' : 'L');
    const axleState = value => typeof value === 'boolean' ? labels[value ? 'on' : 'off'] : missing;
    const truck = configs.truck ?? {};
    const job = activeJob(configs);
    const jobData = job?.job ?? {};
    const coach = job?.type === 'coach';
    const stage = jobData['bus.stages.current'];
    const now = channels['game.time'];
    const cruise = channels['truck.cruise_control'];
    const trailer = channels['trailer.0.connected'] ?? channels['trailer.connected'];

    set('profile', ats ? 'ATS' : game === 1 ? 'ETS2' : '');
    set('game-version', gameVersion || missing);
    const { brand, name } = truck;
    const vehicleName = brand && name && name.toLocaleLowerCase().startsWith(brand.toLocaleLowerCase())
        ? name : [brand, name].filter(Boolean).join(' ');
    set('vehicle-name', vehicleName || missing);
    set('plate', [truck['license.plate'], truck['license.plate.country']].filter(Boolean).join(' · ') || missing);
    const forward = truck['gears.forward'];
    const reverse = truck['gears.reverse'];
    set('gear-count', Number.isFinite(forward) || Number.isFinite(reverse) ? `${number(forward)} / ${number(reverse)}` : missing);
    renderInstruments(fields, {
        game, speed, limit, speedUnit, gear: channels['truck.displayed.gear'] ?? vehicle?.gear,
        rpm: vehicle?.engineRpm, rpmLimit: truck['rpm.limit'],
        left: vehicle?.leftIndicator, right: vehicle?.rightIndicator
    }, labels, number);
    const cruising = Number.isFinite(cruise) && cruise > 0;
    fields['cruise-readout'].hidden = !cruising;
    if (cruising) {
        renderSignal(fields['cruise-icon'], true, labels, labels.cruise);
        set('cruise', withUnit(cruise * 3.6 * units.distanceFactor, speedUnit));
    }
    set('odometer', distance(channels['truck.odometer']));

    percentage('fuel', ratio(vehicle?.fuelPercent, 100));
    percentage('adblue', ratio(channels['truck.adblue'], truck['adblue.capacity']));
    refreshFuelSource(game, simulated, vehicle, sessionId, truck);
    const fuelRange = channels['truck.fuel.range'];
    const consumption = channels['truck.fuel.consumption.average'];
    const range = stableFuelReading('range', fuelRange, Number.isFinite(fuelRange) &&
        (fuelRange > 0 || (fuelRange === 0 && channels['truck.fuel.amount'] === 0)));
    const fuelConsumption = stableFuelReading('consumption', consumption, Number.isFinite(consumption) && consumption > 0);
    set('range', distance(range));
    set('consumption', fuelConsumption > 0
        ? reading(units.gallons && units.miles ? 2.35214583 / fuelConsumption : fuelConsumption * 100,
            units.gallons && units.miles ? 'mpg' : 'L/100 km') : missing);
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

    const origin = coach ? jobData['source_stop.name']?.[stage] : jobData['source.city'];
    const destination = coach ? jobData['destination_stop.name']?.[stage] : jobData['destination.city'];
    set('route-destination', destination || labels[routeActive ? 'activeRoute' : 'noRoute']);
    set('distance', routeActive ? distance(routeMeters / 1000) : missing);
    set('duration', routeActive ? duration(routeSeconds / 60) : missing);
    set('arrival', routeActive && Number.isFinite(routeSeconds) && routeSeconds >= 0
        ? gameTime(now + Math.round(routeSeconds / 60)) : missing);
    set('clock', gameTime(now));
    const rest = channels['rest.stop'];
    set('rest', Number.isFinite(rest) ? duration(Math.max(0, rest)) : missing);

    const cargo = simulated && jobData['cargo.id'] === 'steel_coils' ? labels.demoCargo : jobData.cargo;
    set('job-name', job ? cargo || labels[job.type] : labels.noJob);
    set('origin', origin || missing);
    const mass = jobData['cargo.mass'];
    set('mass', withUnit(units.pounds ? mass * 2.20462262 : mass, units.pounds ? 'lb' : 'kg'));
    set('reward', money(jobData.income));
    set('planned', distance(jobData['planned_distance.km']));
    const deadline = !coach && jobData['delivery.time'] > 0 ? jobData['delivery.time'] : NaN;
    set('deadline', gameTime(deadline));
    const remaining = deadline - now;
    set('deadline-left', remaining < 0 ? labels.overdue + ' · ' + duration(-remaining) : duration(remaining));
    renderWear('trailer-wear-average', trailerWear.map(part => [
        `trailer-${part}`, trailer === true
            ? channels[`trailer.0.wear.${part}`] ?? channels[`trailer.wear.${part}`] : NaN
    ]));
    const cargoDamage = channels['job.cargo.damage'];
    percentage('damage', job?.type === 'freight' && validFraction(cargoDamage) ? cargoDamage : NaN);

    for (const [key, channel] of signals) {
        const raw = channels[channel];
        const value = Number.isFinite(raw) ? raw > 0 : raw;
        const label = key === 'retarder' && value === true ? `${labels[key]} ${number(raw)}` : labels[key];
        renderSignal(fields[`signal-${key}`], value, labels, label);
    }
});
