import { useMemo, useState } from "react";
import type { WeatherEntry } from "../api/types";

type SortKey = "date" | "minTemperatureF" | "maxTemperatureF" | "precipitationInches";
type SortDirection = "asc" | "desc";

interface WeatherTableProps {
    readonly entries: WeatherEntry[];
}

const columns: { key: SortKey; label: string }[] = [
    { key: "date", label: "Date" },
    { key: "minTemperatureF", label: "Min temp (°F)" },
    { key: "maxTemperatureF", label: "Max temp (°F)" },
    { key: "precipitationInches", label: "Precipitation (in)" },
];

const dateFormatter = new Intl.DateTimeFormat("en-US", {
    year: "numeric",
    month: "short",
    day: "numeric",
    timeZone: "UTC",
});

const temperatureFormatter = new Intl.NumberFormat("en-US", {
    minimumFractionDigits: 1,
    maximumFractionDigits: 1,
});

const precipitationFormatter = new Intl.NumberFormat("en-US", {
    minimumFractionDigits: 2,
    maximumFractionDigits: 3,
});

/**
 * Sortable table of daily weather entries. Missing values always sort
 * last, in both directions, so an error row never masquerades as the
 * coldest or driest day.
 */
export function WeatherTable({ entries }: Readonly<WeatherTableProps>) {
    const [sortKey, setSortKey] = useState<SortKey>("date");
    const [sortDirection, setSortDirection] = useState<SortDirection>("asc");

    const sortedEntries = useMemo(
        () =>
            [...entries].sort((a, b) =>
                compareEntries(a, b, sortKey, sortDirection),
            ),
        [entries, sortKey, sortDirection],
    );

    const toggleSort = (key: SortKey) => {
        if (sortKey === key) {
            setSortDirection((direction) => (direction === "asc" ? "desc" : "asc"));
        } else {
            setSortKey(key);
            setSortDirection("asc");
        }
    };

    const ariaSort = (key: SortKey): "ascending" | "descending" | "none" => {
        if (sortKey !== key) {
            return "none";
        }
        return sortDirection === "asc" ? "ascending" : "descending";
    };

    const sortIndicator = (key: SortKey): string => {
        if (sortKey !== key) {
            return "";
        }
        return sortDirection === "asc" ? "↑" : "↓";
    };

    return (
        <div className="table-wrapper">
            <table className="weather-table">
                <caption>
                    Historical daily weather. Activate a column heading to sort.
                </caption>
                <thead>
                    <tr>
                        {columns.map((column) => (
                            <th key={column.key} scope="col" aria-sort={ariaSort(column.key)}>
                                <button type="button" onClick={() => toggleSort(column.key)}>
                                    {column.label}
                                    <span aria-hidden="true">{sortIndicator(column.key)}</span>
                                </button>
                            </th>
                        ))}
                        <th scope="col">Status</th>
                    </tr>
                </thead>
                <tbody>
                    {sortedEntries.map((entry) => (
                        <tr key={entry.date}>
                            <td>{formatDate(entry.date)}</td>
                            <td>{formatValue(entry.minTemperatureF, temperatureFormatter)}</td>
                            <td>{formatValue(entry.maxTemperatureF, temperatureFormatter)}</td>
                            <td>
                                {formatValue(entry.precipitationInches, precipitationFormatter)}
                            </td>
                            <td>
                                <span
                                    className={
                                        entry.status === "ok" ? "status-ok" : "status-problem"
                                    }
                                >
                                    {entry.status === "ok" ? "OK" : entry.status}
                                </span>
                                {entry.errorMessage && (
                                    <span className="error-message">{entry.errorMessage}</span>
                                )}
                            </td>
                        </tr>
                    ))}
                </tbody>
            </table>
        </div>
    );
}

function compareEntries(
    a: WeatherEntry,
    b: WeatherEntry,
    sortKey: SortKey,
    sortDirection: SortDirection,
): number {
    if (sortKey === "date") {
        const comparison = a.date.localeCompare(b.date);
        return sortDirection === "asc" ? comparison : -comparison;
    }

    const aValue = a[sortKey];
    const bValue = b[sortKey];

    if (aValue === null && bValue === null) {
        return a.date.localeCompare(b.date);
    }

    // Missing values stay last whichever way the column is sorted.
    if (aValue === null) {
        return 1;
    }

    if (bValue === null) {
        return -1;
    }

    const comparison = aValue - bValue;
    if (comparison === 0) {
        return a.date.localeCompare(b.date);
    }

    return sortDirection === "asc" ? comparison : -comparison;
}

function formatDate(isoDate: string): string {
    // Parse as UTC so the displayed day never shifts with the viewer's zone.
    return dateFormatter.format(new Date(`${isoDate}T00:00:00Z`));
}

function formatValue(
    value: number | null,
    formatter: Intl.NumberFormat,
): string {
    return value === null ? "—" : formatter.format(value);
}