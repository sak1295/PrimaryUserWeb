import React from 'react';
import { createRoot } from 'react-dom/client';
import StatisticsDashboard from './Components/StatisticsDashboard';

document.addEventListener('DOMContentLoaded', () => {
    const container = document.getElementById('react-statistics-root');
    if (container) {
        const root = createRoot(container);
        root.render(
            <React.StrictMode>
                <StatisticsDashboard />
            </React.StrictMode>
        );
    }
});