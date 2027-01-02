import { connectExample, missing } from './example-dashboard.js';
import { formatGear, renderSignal, renderSpeedLimit } from './instruments.js';

await connectExample(({
    fields, labels, vehicle, channels, number, withUnit, speedUnit, distance, duration,
    game, routeMeters, routeSeconds, speed, limit, set
}) => {
    set('speed', number(speed));
    set('speed-unit', speedUnit);
    renderSpeedLimit(fields, limit, speedUnit, number, game);
    fields.speed.dataset.over = String(speed > limit + 1);
    renderSignal(fields.left, vehicle?.leftIndicator, labels, labels.left);
    renderSignal(fields.right, vehicle?.rightIndicator, labels, labels.right);

    const gear = channels['truck.displayed.gear'] ?? vehicle?.gear;
    set('gear', formatGear(gear, number));
    set('rpm', withUnit(vehicle?.engineRpm, 'rpm'));
    set('fuel', Number.isFinite(vehicle?.fuelPercent) ? number(vehicle.fuelPercent) + '%' : missing);
    set('distance', Number.isFinite(routeMeters) ? distance(routeMeters / 1000) : missing);
    set('duration', Number.isFinite(routeSeconds) ? duration(routeSeconds / 60) : missing);
});
