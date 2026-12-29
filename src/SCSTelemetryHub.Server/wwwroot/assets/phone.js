import { connectExample, missing } from './example-dashboard.js';
import { renderSpeedLimit } from './instruments.js';

await connectExample(({
    fields, vehicle, channels, number, withUnit, speedUnit, distance, duration,
    game, routeActive, routeMeters, routeSeconds, speed, limit, set
}) => {
    set('speed', number(speed));
    set('speed-unit', speedUnit);
    renderSpeedLimit(fields, limit, speedUnit, number, game);
    fields.speed.dataset.over = String(speed > limit + 1);
    fields.left.dataset.on = String(vehicle?.leftIndicator === true);
    fields.right.dataset.on = String(vehicle?.rightIndicator === true);

    const gear = channels['truck.displayed.gear'] ?? vehicle?.gear;
    set('gear', gear === 0 ? 'N' : gear < 0 ? 'R' + number(-gear) : number(gear));
    set('rpm', withUnit(vehicle?.engineRpm, 'rpm'));
    set('fuel', Number.isFinite(vehicle?.fuelPercent) ? number(vehicle.fuelPercent) + '%' : missing);
    set('distance', routeActive ? distance(routeMeters / 1000) : missing);
    set('duration', routeActive ? duration(routeSeconds / 60) : missing);
});
