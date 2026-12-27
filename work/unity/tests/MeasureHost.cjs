// Measure background load before starting the standalone player. A slow
// benchmark on a saturated PC is useful stress data, but a poor comparison.
const os = require('node:os');
const snapshot = () => os.cpus().reduce((a, {times: t}) => ({
    total: a.total + t.user + t.nice + t.sys + t.idle, idle: a.idle + t.idle
}), {total: 0, idle: 0});
function summarize(before, after, elapsedMs) {
    const delta = after.total - before.total, idle = after.idle - before.idle;
    const valid = delta > 0 && idle >= 0 && idle <= delta;
    const percent = valid ? Math.round((1 - idle / delta) * 1000) / 10 : null;
    return {
        busyPercent: percent,
        intervalMs: Math.round(elapsedMs),
        state: !valid ? 'unavailable' : percent >= 80 || elapsedMs > 1250 ? 'busy' : 'sampled'
    };
}
if (require.main === module) {
    const start = snapshot(), clock = process.hrtime.bigint();
    setTimeout(() => {
        const result = summarize(start, snapshot(), Number(process.hrtime.bigint() - clock) / 1e6);
        console.log(JSON.stringify({utc: new Date().toISOString(), threads: os.cpus().length, ...result}));
    }, 1000);
}
module.exports = {summarize};
