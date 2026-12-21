import type { WeatherResponse } from "./types";

interface ProblemDetails {
    title?: unknown;
    detail?: unknown;
}

/**
 * Loads the aggregated historical weather from the backend.
 *
 * The Vite dev server proxies /api to the API on port 5000, so this stays
 * a same-origin relative request in development. A ProblemDetails body
 * from the backend is surfaced by its detail text; a network failure gets
 * a message that points at the likely cause.
 */
export async function fetchWeather(signal: AbortSignal): Promise<WeatherResponse> {
    let response: Response;

    try {
        response = await fetch("/api/weather", {
            signal,
            headers: { Accept: "application/json" },
        });
    } catch (error) {
        if (error instanceof DOMException && error.name === "AbortError") {
            throw error;
        }

        throw new Error(
            "Could not reach the weather API. Is the backend running on port 5000?",
        );
    }

    if (!response.ok) {
        throw new Error(await readProblemDetail(response));
    }

    return (await response.json()) as WeatherResponse;
}

async function readProblemDetail(response: Response): Promise<string> {
    try {
        const problem = (await response.json()) as ProblemDetails;

        if (typeof problem.detail === "string" && problem.detail.length > 0) {
            return problem.detail;
        }

        if (typeof problem.title === "string" && problem.title.length > 0) {
            return problem.title;
        }
    } catch {
        // A non-JSON error body falls through to the status-based message.
    }

    return `Weather request failed with status ${response.status}.`;
}