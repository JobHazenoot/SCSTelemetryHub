import { write } from './dashboard-ui.js';
import { renderInstruments, renderSignal } from './instruments.js';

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

export function mountSignals() {
    const signalList = document.getElementById('signal-readouts');
    if (!signalList) return;
    for (const [key, , icon] of signals) {
        const item = document.createElement('li');
        const indicator = document.createElement('span');
        indicator.id = `signal-${key}`;
        indicator.className = `signal-icon signal-${icon}`;
        indicator.setAttribute('role', 'img');
        item.append(indicator);
        signalList.append(item);
    }
}

export function renderSignals(fields, channels, labels, number) {
    if (!fields['signal-readouts']) return;
    for (const [key, channel] of signals) {
        const raw = channels[channel];
        const value = Number.isFinite(raw) ? raw > 0 : raw;
        const label = key === 'retarder' && value === true ? `${labels[key]} ${number(raw)}` : labels[key];
        const indicator = fields[`signal-${key}`];
        indicator.closest('li').hidden = typeof value !== 'boolean';
        renderSignal(indicator, value, labels, label);
    }
}

export function renderDrivingPanel({
    fields, labels, number, vehicle, channels, truck, game, speed, limit, speedUnit, distanceFactor, range
}) {
    renderInstruments(fields, {
        game, speed, limit, speedUnit, gear: channels['truck.displayed.gear'] ?? vehicle?.gear,
        rpm: vehicle?.engineRpm, rpmLimit: truck?.['rpm.limit'],
        left: vehicle?.leftIndicator, right: vehicle?.rightIndicator
    }, labels, number);
    write(fields['instrument-profile'], game === 2 ? 'ATS' : game === 1 ? 'ETS2' : '');

    const fuel = vehicle?.fuelPercent;
    const knownFuel = Number.isFinite(fuel);
    const fuelText = knownFuel ? number(fuel) + '%' : '—';
    write(fields.fuel, fuelText);
    fields['fuel-meter'].dataset.known = String(knownFuel);
    fields['fuel-meter'].setAttribute('aria-hidden', String(!knownFuel));
    if (knownFuel) fields['fuel-meter'].value = fuel;
    fields['fuel-meter'].setAttribute('aria-valuetext', knownFuel ? fuelText : labels.unknown);
    write(fields.range, range);

    const cruise = channels['truck.cruise_control'];
    const cruising = Number.isFinite(cruise) && cruise > 0;
    fields['cruise-readout'].hidden = !cruising;
    if (cruising) {
        renderSignal(fields['cruise-icon'], true, labels, labels.cruise);
        write(fields.cruise, number(cruise * 3.6 * distanceFactor) + ' ' + speedUnit);
    }
}
