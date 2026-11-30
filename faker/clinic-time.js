// Clinic hours are wall-clock times in the clinic's time zone. Days are handled as "labels":
// the UTC epoch ms of the local calendar date at 00:00, so getUTCDay() gives the local weekday.

export const defaultClinicTimeZone = "Asia/Colombo";

const minute = 60_000;
const day = 24 * 60 * minute;
const formatters = new Map();

function formatterFor(timeZone) {
  let formatter = formatters.get(timeZone);
  if (!formatter) {
    formatter = new Intl.DateTimeFormat("en-US", {
      timeZone,
      hourCycle: "h23",
      year: "numeric",
      month: "numeric",
      day: "numeric",
      hour: "numeric",
      minute: "numeric",
      second: "numeric",
    });
    formatters.set(timeZone, formatter);
  }
  return formatter;
}

/** Offset of the zone from UTC at the given instant, in ms (Asia/Colombo: +5.5h). */
export function zoneOffsetMs(timeZone, instantMs) {
  const parts = Object.fromEntries(
    formatterFor(timeZone).formatToParts(new Date(instantMs)).map((part) => [part.type, part.value]),
  );
  const wallMs = Date.UTC(+parts.year, +parts.month - 1, +parts.day, +parts.hour, +parts.minute, +parts.second);
  return wallMs - (instantMs - (((instantMs % 1000) + 1000) % 1000));
}

/** Local calendar day (as a label) that the instant falls on in the zone. */
export function localDay(timeZone, instantMs) {
  const wallMs = instantMs + zoneOffsetMs(timeZone, instantMs);
  return wallMs - (((wallMs % day) + day) % day);
}

/** Instant at which the zone's wall clock reads `minutes` past midnight on the given day label. */
export function zonedInstant(timeZone, dayLabelMs, minutes) {
  const wallMs = dayLabelMs + minutes * minute;
  const guess = wallMs - zoneOffsetMs(timeZone, wallMs);
  return wallMs - zoneOffsetMs(timeZone, guess);
}
