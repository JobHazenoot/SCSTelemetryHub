const translations = {
    en: {
        overview: 'Telemetry overview', overviewTitle: 'SCS Telemetry Hub · Telemetry overview',
        overviewText: 'Driving, route, job and vehicle data in one view for a second monitor.',
        openOverview: 'Open telemetry overview',
        vehicleOverview: 'Vehicle overview', vehicleTitle: 'SCS Telemetry Hub · Vehicle overview',
        vehicleOverviewText: 'Vehicle details, tanks, axles, systems, wear and damage.', openVehicle: 'Open vehicle overview',
        gameEvents: 'Game events', eventsTitle: 'SCS Telemetry Hub · Game events',
        gameEventsText: 'The ten most recent events, including deliveries, fines and ferry trips.', openEvents: 'Open game events',
        departureCompany: 'Departure company',
        recentEvents: 'Recent game events', eventSequence: 'Latest event number',
        noEvents: 'No game events yet', noEventData: 'Event data unavailable',
        eventDelivered: 'Job completed', eventCancelled: 'Job cancelled', eventFine: 'Fine received',
        eventBusCompleted: 'Coach service completed', eventSatisfaction: 'satisfaction',
        eventToll: 'Toll paid', eventFerry: 'Ferry used', eventTrain: 'Train used',
        fineOffences: {
            crash: 'Collision', avoid_sleeping: 'Missed rest break', wrong_way: 'Wrong-way driving',
            speeding_camera: 'Speeding (camera)', no_lights: 'Driving without lights', red_signal: 'Running a red light',
            speeding: 'Speeding', avoid_weighing: 'Skipped weigh station', illegal_trailer: 'Illegal trailer',
            avoid_inspection: 'Skipped inspection', illegal_border_crossing: 'Illegal border crossing',
            hard_shoulder_violation: 'Hard shoulder violation', damaged_vehicle_usage: 'Driving a damaged vehicle',
            generic: 'Unspecified offence'
        },
        gameVersion: 'Game version', systemTime: 'System time', plate: 'License plate', gears: 'Gears (forward / reverse)',
        gameTelemetryApi: 'Game telemetry API',
        sdkVersionDetails: 'SCS SDK {sdk} · plugin API {plugin} · negotiated API {negotiated} · game API in SDK {expected}',
        tanks: 'Tanks and consumption', systems: 'Vehicle systems', wear: 'Vehicle wear',
        condition: 'Wear and damage', firstTrailerWear: 'First trailer wear',
        averageWear: 'Average wear', damageHeading: 'Damage',
        signals: 'Signals and warnings', odometer: 'Odometer', clutch: 'Clutch',
        adblue: 'AdBlue', consumption: 'Average fuel use', fuelAmount: 'Fuel remaining',
        axles: 'Wheels and axles', wheelContact: 'Wheels on the ground', liftAxle: 'Vehicle lift axle', trailerAxle: 'Trailer lift axle',
        airPressure: 'Brake air pressure', oilPressure: 'Oil pressure', coolantTemp: 'Coolant temperature',
        oilTemp: 'Oil temperature', brakeTemp: 'Brake temperature', battery: 'Battery voltage',
        backlight: 'Dashboard lighting', enginePart: 'Engine', transmission: 'Transmission',
        cabin: 'Cabin', chassis: 'Chassis', wheels: 'Wheels', bodywork: 'Bodywork', electric: 'Electrical power',
        fuelWarning: 'Low fuel', adblueWarning: 'Low AdBlue', oilWarning: 'Oil pressure warning',
        temperatureWarning: 'Coolant warning', batteryWarning: 'Battery warning',
        dashboards: 'Dashboards', choose: 'Choose a dashboard', chooserTitle: 'SCS Telemetry Hub · Dashboards',
        driving: 'Driving dashboard', drivingText: 'Speed, gear and vehicle status alongside your route and fuel.',
        monitor: 'Telemetry monitor', monitorText: 'A compact view of the individual values for testing a connection or developing a dashboard.',
        openDriving: 'Open driving dashboard', openMonitor: 'Open telemetry monitor',
        phone: 'Compact driving view', phoneTitle: 'SCS Telemetry Hub · Compact driving view',
        phoneText: 'Large speed and gear readouts with fuel and the speed limit, sized for a phone.',
        openPhone: 'Open compact view',
        trip: 'Trip and job overview', tripTitle: 'SCS Telemetry Hub · Trip and job overview',
        tripText: 'Route distance, time remaining and current job details side by side for a tablet.',
        openTrip: 'Open trip overview',
        currentJob: 'Current job', noJob: 'No active job', origin: 'Departure',
        destination: 'Destination', cargo: 'Cargo', cargoMass: 'Cargo weight', cargoDamage: 'Cargo damage',
        reward: 'Expected income', overdue: 'Overdue',
        plannedDistance: 'Planned distance', rest: 'Next rest',
        freight: 'Freight', car: 'Car delivery', coach: 'Coach service', stage: 'Stage', demoCargo: 'Steel coils',
        busDeparture: 'Departure (game time)', busArrival: 'Arrival (game time)',
        scheduledTime: 'scheduled', actualTime: 'actual', plannedPassengers: 'Planned passengers',
        boarding: 'boarding', alighting: 'alighting', passengerSatisfaction: 'Passenger satisfaction',
        checking: 'Connecting…', offline: 'Server unavailable', waiting: 'Waiting for the game',
        noVehicle: 'Load a vehicle in the game', paused: 'Paused', demo: 'Demo mode', live: 'Live',
        route: 'Route', noRoute: 'No route information', activeRoute: 'Active route', jobDestination: 'Job destination',
        distance: 'Distance left', travelTime: 'Time left',
        speed: 'Speed', engine: 'Engine speed', gear: 'Gear', fuel: 'Fuel', range: 'Range',
        vehicle: 'Vehicle', lights: 'Low beam', highBeam: 'High beam', parking: 'Parking brake', cruise: 'Cruise',
        hazard: 'Hazard lights', airWarning: 'Low brake air', unknown: 'Unavailable',
        engineBrake: 'Engine brake', retarder: 'Retarder',
        beacon: 'Beacon lights', differentialLock: 'Differential lock', wipers: 'Wipers',
        limit: 'Speed limit', left: 'Left indicator', right: 'Right indicator', gameTime: 'Game time', on: 'On', off: 'Off',
        raw: 'Open raw JSON', updated: 'Last update', steering: 'Steering', throttle: 'Throttle', brake: 'Brake',
        connection: 'Connection', driveTitle: 'SCS Telemetry Hub · Driving dashboard',
        fullScreen: 'Full screen', expandView: 'Expand view', compactView: 'Compact view',
        stale: 'Connection lost · Last received values', diagnostics: 'Diagnostics', controls: 'Controls',
        recommended: 'Default', share: 'Open on another device', shareHint: 'Scan the QR code on a device on the same local network.',
        shareUnavailable: 'No network address available. Enable local network access in setup and start the server again.',
        shareError: 'The network address could not be loaded.', address: 'Network address', qr: 'QR code for the dashboard picker',
        arrival: 'Estimated arrival (game time)', deadline: 'Delivery deadline (game time)', timeToDeliver: 'Time to deliver',
        deadlineReal: 'Delivery deadline (local time)', timeToDeliverReal: 'Real time left',
        deadlineSeeGame: 'See World of Trucks in game', setRealDeadline: 'World of Trucks · Set time left',
        realDeadlineInput: 'Time left shown in the game (hh:mm)', applyRealDeadline: 'Start timer',
        resumeRealDeadline: 'Same contract? Resume saved timer',
        monitorTitle: 'SCS Telemetry Hub · Telemetry monitor', hours: 'h', minutes: 'min',
        sessionHint: 'Start ETS2 or ATS, or use demo mode in the tray app.'
    },
    nl: {
        overview: 'Telemetrieoverzicht', overviewTitle: 'SCS Telemetry Hub · Telemetrieoverzicht',
        overviewText: 'Rij-, route-, opdracht- en voertuiggegevens samen op je tweede monitor.',
        openOverview: 'Telemetrieoverzicht openen',
        vehicleOverview: 'Voertuigoverzicht', vehicleTitle: 'SCS Telemetry Hub · Voertuigoverzicht',
        vehicleOverviewText: 'Voertuiggegevens, tanks, assen, systemen, slijtage en schade.', openVehicle: 'Voertuigoverzicht openen',
        gameEvents: 'Spelgebeurtenissen', eventsTitle: 'SCS Telemetry Hub · Spelgebeurtenissen',
        gameEventsText: 'De tien nieuwste gebeurtenissen, zoals afleveringen, boetes en overtochten.', openEvents: 'Spelgebeurtenissen openen',
        departureCompany: 'Vertrekbedrijf',
        recentEvents: 'Recente spelgebeurtenissen', eventSequence: 'Laatste gebeurtenisnummer',
        noEvents: 'Nog geen spelgebeurtenissen', noEventData: 'Gebeurtenisgegevens niet beschikbaar',
        eventDelivered: 'Opdracht voltooid', eventCancelled: 'Opdracht geannuleerd', eventFine: 'Boete gekregen',
        eventBusCompleted: 'Busrit voltooid', eventSatisfaction: 'tevredenheid',
        eventToll: 'Tol betaald', eventFerry: 'Veerboot gebruikt', eventTrain: 'Trein gebruikt',
        fineOffences: {
            crash: 'Aanrijding', avoid_sleeping: 'Rustpauze overgeslagen', wrong_way: 'Spookrijden',
            speeding_camera: 'Te hard gereden (flitspaal)', no_lights: 'Rijden zonder verlichting', red_signal: 'Door rood gereden',
            speeding: 'Te hard gereden', avoid_weighing: 'Weegstation overgeslagen', illegal_trailer: 'Niet-toegestane trailer',
            avoid_inspection: 'Inspectie overgeslagen', illegal_border_crossing: 'Illegale grensovergang',
            hard_shoulder_violation: 'Ongeoorloofd gebruik van de vluchtstrook', damaged_vehicle_usage: 'Rijden met een beschadigd voertuig',
            generic: 'Reden onbekend'
        },
        gameVersion: 'Spelversie', systemTime: 'Systeemtijd', plate: 'Kenteken', gears: 'Versnellingen (vooruit / achteruit)',
        gameTelemetryApi: 'Telemetrie-API spel',
        sdkVersionDetails: 'SCS SDK {sdk} · plugin-API {plugin} · gekozen API {negotiated} · spel-API in SDK {expected}',
        tanks: 'Tanks en verbruik', systems: 'Voertuigsystemen', wear: 'Voertuigslijtage',
        condition: 'Slijtage en schade', firstTrailerWear: 'Slijtage eerste trailer',
        averageWear: 'Gemiddelde slijtage', damageHeading: 'Schade',
        signals: 'Signalen en waarschuwingen', odometer: 'Kilometerstand', clutch: 'Koppeling',
        adblue: 'AdBlue', consumption: 'Gemiddeld verbruik', fuelAmount: 'Brandstof over',
        axles: 'Wielen en assen', wheelContact: 'Wielen aan de grond', liftAxle: 'Liftas voertuig', trailerAxle: 'Liftas trailer',
        airPressure: 'Remluchtdruk', oilPressure: 'Oliedruk', coolantTemp: 'Koelvloeistoftemperatuur',
        oilTemp: 'Olietemperatuur', brakeTemp: 'Remtemperatuur', battery: 'Accuspanning',
        backlight: 'Dashboardverlichting', enginePart: 'Motor', transmission: 'Transmissie',
        cabin: 'Cabine', chassis: 'Chassis', wheels: 'Wielen', bodywork: 'Opbouw', electric: 'Contact',
        fuelWarning: 'Weinig brandstof', adblueWarning: 'Weinig AdBlue', oilWarning: 'Oliedrukwaarschuwing',
        temperatureWarning: 'Koelvloeistofwaarschuwing', batteryWarning: 'Accuwaarschuwing',
        dashboards: 'Dashboards', choose: 'Kies een dashboard', chooserTitle: 'SCS Telemetry Hub · Dashboards',
        driving: 'Rijdashboard', drivingText: 'Snelheid, versnelling en voertuigstatus naast je route en brandstof.',
        monitor: 'Telemetriemonitor', monitorText: 'Een compacte weergave van losse waarden om de verbinding te testen of een dashboard te ontwikkelen.',
        openDriving: 'Rijdashboard openen', openMonitor: 'Telemetriemonitor openen',
        phone: 'Compacte rijweergave', phoneTitle: 'SCS Telemetry Hub · Compacte rijweergave',
        phoneText: 'Grote cijfers voor snelheid en versnelling, met brandstof en snelheidslimiet. Voor je telefoon.',
        openPhone: 'Compacte weergave openen',
        trip: 'Rit- en opdrachtoverzicht', tripTitle: 'SCS Telemetry Hub · Rit- en opdrachtoverzicht',
        tripText: 'Routeafstand, resterende rijtijd en opdrachtgegevens naast elkaar op een tablet.',
        openTrip: 'Ritoverzicht openen',
        currentJob: 'Huidige opdracht', noJob: 'Geen actieve opdracht', origin: 'Vertrek',
        destination: 'Bestemming', cargo: 'Lading', cargoMass: 'Ladinggewicht', cargoDamage: 'Ladingschade',
        reward: 'Verwachte opbrengst', overdue: 'Te laat',
        plannedDistance: 'Geplande afstand', rest: 'Volgende rustpauze',
        freight: 'Vracht', car: 'Autobezorging', coach: 'Busrit', stage: 'Etappe', demoCargo: 'Staalrollen',
        busDeparture: 'Vertrek (speltijd)', busArrival: 'Aankomst (speltijd)',
        scheduledTime: 'gepland', actualTime: 'werkelijk', plannedPassengers: 'Geplande passagiers',
        boarding: 'instappen', alighting: 'uitstappen', passengerSatisfaction: 'Passagierstevredenheid',
        checking: 'Verbinding maken…', offline: 'Server onbereikbaar', waiting: 'Wachten op het spel',
        noVehicle: 'Laad een voertuig in het spel', paused: 'Gepauzeerd', demo: 'Demomodus', live: 'Live',
        route: 'Route', noRoute: 'Geen routegegevens', activeRoute: 'Actieve route', jobDestination: 'Opdrachtbestemming',
        distance: 'Afstand te gaan', travelTime: 'Rijtijd te gaan',
        speed: 'Snelheid', engine: 'Toerental', gear: 'Versnelling', fuel: 'Brandstof', range: 'Actieradius',
        vehicle: 'Voertuig', lights: 'Dimlicht', highBeam: 'Grootlicht', parking: 'Parkeerrem', cruise: 'Cruise',
        hazard: 'Alarmlichten', airWarning: 'Lage remluchtdruk', unknown: 'Onbeschikbaar',
        engineBrake: 'Motorrem', retarder: 'Retarder',
        beacon: 'Zwaailichten', differentialLock: 'Differentieelslot', wipers: 'Ruitenwissers',
        limit: 'Snelheidslimiet', left: 'Richtingaanwijzer links', right: 'Richtingaanwijzer rechts', gameTime: 'Speltijd', on: 'Aan', off: 'Uit',
        raw: 'Ruwe JSON openen', updated: 'Laatste update', steering: 'Stuurstand', throttle: 'Gas', brake: 'Rem',
        connection: 'Verbinding', driveTitle: 'SCS Telemetry Hub · Rijdashboard',
        fullScreen: 'Schermvullend', expandView: 'Weergave vergroten', compactView: 'Compacte weergave',
        stale: 'Verbinding verbroken · Laatst ontvangen waarden', diagnostics: 'Diagnose', controls: 'Bediening',
        recommended: 'Standaard', share: 'Open op een ander apparaat', shareHint: 'Scan de QR-code met een apparaat op hetzelfde lokale netwerk.',
        shareUnavailable: 'Geen netwerkadres beschikbaar. Schakel lokale netwerktoegang in via de setup en start de server opnieuw.',
        shareError: 'Het netwerkadres kon niet worden opgehaald.', address: 'Netwerkadres', qr: 'QR-code voor de dashboardkiezer',
        arrival: 'Verwachte aankomst (speltijd)', deadline: 'Afleverdeadline (speltijd)', timeToDeliver: 'Tijd tot deadline',
        deadlineReal: 'Afleverdeadline (lokale tijd)', timeToDeliverReal: 'Echte tijd tot deadline',
        deadlineSeeGame: 'Zie World of Trucks in het spel', setRealDeadline: 'World of Trucks · Resterende tijd instellen',
        realDeadlineInput: 'Resterende tijd in het spel (uu:mm)', applyRealDeadline: 'Start timer',
        resumeRealDeadline: 'Dezelfde opdracht? Hervat de opgeslagen timer',
        monitorTitle: 'SCS Telemetry Hub · Telemetriemonitor', hours: 'u', minutes: 'min',
        sessionHint: 'Start ETS2 of ATS, of gebruik de demomodus in de tray-app.'
    }
};

export async function setupLanguage() {
    let language = 'en';
    try {
        const response = await fetch('/api/v1/ui-language', { signal: AbortSignal.timeout(2000) });
        if (response.ok && (await response.json()).language === 'nl') language = 'nl';
    } catch {
        // The dashboard still renders if the server is temporarily unreachable.
    }
    const labels = translations[language];
    document.documentElement.lang = language;
    document.title = labels[document.body.dataset.title];
    for (const element of document.querySelectorAll('[data-text]')) {
        element.textContent = labels[element.dataset.text];
    }
    for (const element of document.querySelectorAll('[data-label]')) {
        element.setAttribute('aria-label', labels[element.dataset.label]);
    }
    return { labels, language };
}

export function displayUnits(snapshot) {
    const ats = snapshot?.connected === true && snapshot.game === 2;
    const miles = snapshot?.units?.miles ?? ats;
    return {
        miles,
        gallons: snapshot?.units?.gallons ?? ats,
        fahrenheit: snapshot?.units?.fahrenheit ?? ats,
        pounds: snapshot?.units?.pounds ?? ats,
        distanceFactor: miles ? .6213711922 : 1,
        speedUnit: miles ? 'mph' : 'km/h',
        distanceUnit: miles ? 'mi' : 'km'
    };
}

export function write(element, value) {
    const text = String(value);
    if (element.textContent !== text) element.textContent = text;
}

export function renderConnection(element, snapshot, transport, labels) {
    let state = transport === 'connecting' ? 'checking' : 'offline';
    const stale = transport === 'offline' && snapshot?.connected && snapshot.vehicle &&
        document.body.dataset.title !== 'chooserTitle';
    if (snapshot && transport !== 'offline') {
        if (!snapshot.connected) state = 'waiting';
        else if (snapshot.simulated) state = 'demo';
        else if (snapshot.paused) state = 'paused';
        else if (!snapshot.vehicle) state = 'noVehicle';
        else state = 'live';
    }
    element.dataset.state = state;
    document.body.dataset.stale = String(Boolean(stale));
    write(element.querySelector('span'), labels[stale ? 'stale' : state]);
}

export function subscribe(render) {
    const url = new URL('/api/v1/stream', location.href);
    url.protocol = location.protocol === 'https:' ? 'wss:' : 'ws:';
    let lastFrame = 0;
    let lastSnapshot = null;
    let pollingInProgress = false;
    let stopped = false;
    let socket;
    let retry;

    function receive(snapshot, transport) {
        lastSnapshot = snapshot;
        render(snapshot, transport);
    }

    async function poll() {
        if (stopped || pollingInProgress || Date.now() - lastFrame < 2000) return;
        pollingInProgress = true;
        try {
            const response = await fetch('/api/v1/telemetry', { signal: AbortSignal.timeout(1500), cache: 'no-store' });
            if (!response.ok) throw new Error('Telemetry unavailable');
            const snapshot = await response.json();
            if (!stopped && Date.now() - lastFrame >= 2000) receive(snapshot, 'rest');
        } catch {
            if (!stopped && Date.now() - lastFrame >= 2000) render(lastSnapshot, 'offline');
        } finally {
            pollingInProgress = false;
        }
    }

    function connect() {
        if (stopped) return;
        socket = new WebSocket(url);
        socket.addEventListener('message', event => {
            let snapshot;
            try { snapshot = JSON.parse(event.data); } catch { return; }
            lastFrame = Date.now();
            receive(snapshot, 'websocket');
        });
        socket.addEventListener('close', () => {
            if (!stopped) retry = setTimeout(connect, 1500);
        });
    }

    connect();
    poll();
    const polling = setInterval(poll, 1800);
    window.addEventListener('pagehide', event => {
        if (event.persisted) return;
        stopped = true;
        clearTimeout(retry);
        clearInterval(polling);
        socket?.close();
    });
}
