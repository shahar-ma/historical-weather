import { useCallback, useEffect, useRef, useState } from "react";
import { fetchWeather } from "./api/weatherApi";
import type { WeatherResponse } from "./api/types";
import { WeatherTable } from "./components/WeatherTable";

/**
 * Loads the aggregated weather once on mount and renders its states:
 * loading, error with retry, invalid-date warning, empty, and the
 * sortable table.
 *
 * A request counter plus an AbortController guard against out-of-order
 * completions, including the double effect invocation React StrictMode
 * performs in development: only the latest request may update state.
 */
export default function App() {
    const [data, setData] = useState<WeatherResponse | null>(null);
    const [error, setError] = useState<string | null>(null);
    const [isLoading, setIsLoading] = useState(true);

    const abortControllerRef = useRef<AbortController | null>(null);
    const requestIdRef = useRef(0);

    const load = useCallback(async () => {
        abortControllerRef.current?.abort();

        const controller = new AbortController();
        abortControllerRef.current = controller;
        const requestId = ++requestIdRef.current;

        setIsLoading(true);
        setError(null);

        try {
            const response = await fetchWeather(controller.signal);

            if (requestId === requestIdRef.current) {
                setData(response);
            }
        } catch (loadError) {
            if (controller.signal.aborted || requestId !== requestIdRef.current) {
                return;
            }

            setError(
                loadError instanceof Error
                    ? loadError.message
                    : "Failed to load weather data.",
            );
        } finally {
            if (requestId === requestIdRef.current) {
                setIsLoading(false);
            }
        }
    }, []);

    useEffect(() => {
        void load();

        return () => {
            requestIdRef.current += 1;
            abortControllerRef.current?.abort();
        };
    }, [load]);

    return (
        <main className="container">
            <header className="header">
                <h1>Historical Weather</h1>
                <p className="muted">
                    {data
                        ? `${data.location} · Timezone: ${data.timezone}`
                        : "Daily historical weather for the configured location."}
                </p>
            </header>

            {isLoading && !data && (
                <p className="status" role="status" aria-live="polite">
                    Loading weather data…
                </p>
            )}

            {error && (
                <div className="banner banner-error" role="alert">
                    <span>{error}</span>
                    <button
                        type="button"
                        onClick={() => void load()}
                        disabled={isLoading}
                    >
                        Retry
                    </button>
                </div>
            )}

            {data && data.invalidInputs.length > 0 && (
                <output className="banner banner-warning" >
                    <div>
                        <strong>Ignored invalid dates</strong>
                        <ul className="invalid-list">
                            {data.invalidInputs.map((item) => (
                                <li key={item.rawInput}>
                                    {item.rawInput} ({item.reason})
                                </li>
                            ))}
                        </ul>
                    </div>
                </output>
            )}

            {data && data.entries.length > 0 && (
                <WeatherTable entries={data.entries} />
            )}

            {data?.entries.length === 0 && !isLoading && (
                <p className="muted">No valid weather entries available.</p>
            )}

            {isLoading && data && (
                <p className="status" role="status" aria-live="polite">
                    Refreshing…
                </p>
            )}

            <footer className="footer muted">
                Daily values from Open-Meteo, cached by the backend as JSON.
            </footer>
        </main>
    );
}