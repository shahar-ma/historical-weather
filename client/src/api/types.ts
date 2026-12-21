/**
* Mirrors the JSON returned by GET /api/weather. Property names match the
* backend DTOs after ASP.NET Core's default camelCase serialization.
*/
export type WeatherEntryStatus = "ok" | "no-data" | "error";

/** One valid date's weather result. */
export interface WeatherEntry {
    /** Normalized ISO date, yyyy-MM-dd. */
    date: string;
    /** Daily minimum temperature in Fahrenheit, when available. */
    minTemperatureF: number | null;
    /** Daily maximum temperature in Fahrenheit, when available. */
    maxTemperatureF: number | null;
    /** Daily precipitation sum in inches, when available. */
    precipitationInches: number | null;
    /** Whether this date loaded, had no data, or failed upstream. */
    status: WeatherEntryStatus;
    /** Safe explanation for no-data and error entries. */
    errorMessage: string | null;
}

/** One input line the backend could not parse as a valid date. */
export interface InvalidDateEntry {
    /** The line as read from the dates file. */
    rawInput: string;
    /** Why the line was rejected. */
    reason: string;
}

/** Aggregated response from GET /api/weather. */
export interface WeatherResponse {
    /** Configured location name the weather is for. */
    location: string;
    /** Timezone the daily values are reported in. */
    timezone: string;
    /** One entry per unique valid date, in input order. */
    entries: WeatherEntry[];
    /** Lines that were not valid dates, with reasons. */
    invalidInputs: InvalidDateEntry[];
}