import React, { useState, useEffect } from 'react';
import { BarChart, Bar, XAxis, YAxis, CartesianGrid, Tooltip, ResponsiveContainer } from 'recharts';

const StatisticsDashboard = () => {
    const [stats, setStats] = useState(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState(null);
    const [lastRefresh, setLastRefresh] = useState(new Date());

    const fetchStats = async () => {
        try {
            setLoading(true);
            const response = await fetch('/Home/GetRealDashboardStats');
            if (!response.ok) throw new Error(`HTTP error! status: ${response.status}`);

            const data = await response.json();
            if (data.error) throw new Error(data.error);

            // Conversion de la date JSON en objet Date
            const lastUpdateDate = new Date(parseInt(data.lastUpdate.substr(6)));
            setStats({
                ...data,
                lastUpdate: lastUpdateDate
            });

            setLastRefresh(new Date());
            setError(null);
        } catch (err) {
            setError(`Failed to load statistics: ${err.message}`);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        fetchStats();
        const interval = setInterval(fetchStats, 300000);
        return () => clearInterval(interval);
    }, []);

    const allSourcesZero = stats?.sourceData?.every(source => source.value === 0) ?? true;

    return (
        <div className="container mx-auto p-6 space-y-6">
            {/* Header */}
            <div className="flex justify-between items-center mb-6">
                <h1 className="text-3xl font-bold text-red-600">Statistics Dashboard</h1>
                <button
                    onClick={fetchStats}
                    className="bg-red-600 text-white px-4 py-2 rounded hover:bg-red-700 flex items-center gap-2"
                    disabled={loading}
                >
                    <i className={`fas fa-sync ${loading ? 'fa-spin' : ''}`}></i>
                    {loading ? 'Refreshing...' : 'Refresh'}
                </button>
            </div>

            {error && (
                <div className="bg-red-100 border-l-4 border-red-500 text-red-700 p-4 mb-4">
                    <i className="fas fa-exclamation-circle mr-2"></i>
                    {error}
                </div>
            )}

            {/* Stats Cards */}
            <div className="grid md:grid-cols-3 gap-6">
                <div className="bg-white rounded-lg shadow p-6 hover:shadow-lg transition-shadow">
                    <div className="flex items-center">
                        <div className="bg-red-100 rounded-full p-3">
                            <i className="fas fa-clock text-red-600 text-xl"></i>
                        </div>
                        <div className="ml-4">
                            <p className="text-gray-600">Last Update</p>
                            <p className="text-lg font-semibold">
                                {stats?.lastUpdate.toLocaleString() || 'N/A'}
                            </p>
                        </div>
                    </div>
                </div>

                <div className="bg-white rounded-lg shadow p-6 hover:shadow-lg transition-shadow">
                    <div className="flex items-center">
                        <div className="bg-red-100 rounded-full p-3">
                            <i className="fas fa-users text-red-600 text-xl"></i>
                        </div>
                        <div className="ml-4">
                            <p className="text-gray-600">Total Users</p>
                            <p className="text-lg font-semibold">
                                {stats?.totalUsers?.toLocaleString() || 'N/A'}
                            </p>
                        </div>
                    </div>
                </div>

                <div className="bg-white rounded-lg shadow p-6 hover:shadow-lg transition-shadow">
                    <div className="flex items-center">
                        <div className="bg-red-100 rounded-full p-3">
                            <i className="fas fa-desktop text-red-600 text-xl"></i>
                        </div>
                        <div className="ml-4">
                            <p className="text-gray-600">Total PCs</p>
                            <p className="text-lg font-semibold">
                                {stats?.totalPCs?.toLocaleString() || 'N/A'}
                            </p>
                        </div>
                    </div>
                </div>
            </div>

            {/* Data Sources Status */}
            {stats?.sourceData && (
                <div className="bg-white rounded-lg shadow p-6">
                    <h2 className="text-xl font-semibold mb-4">
                        <i className="fas fa-database mr-2 text-red-600"></i>
                        Data Sources Status
                        {allSourcesZero && (
                            <span className="text-sm text-red-500 ml-2">
                                (Database tables may be empty or not yet synchronized)
                            </span>
                        )}
                    </h2>
                    <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-5 gap-4">
                        {stats.sourceData.map((source) => (
                            <div
                                key={source.name}
                                className="bg-gray-50 p-4 rounded-lg flex items-center justify-between hover:bg-gray-100 transition-colors"
                            >
                                <div className="flex items-center">
                                    <i className={`fas ${source.value > 0 ? 'fa-check text-green-500' : 'fa-exclamation-triangle text-yellow-500'} mr-2`}></i>
                                    <span className="font-medium">{source.name}</span>
                                </div>
                                <span className="text-gray-600">{source.value.toLocaleString()}</span>
                            </div>
                        ))}
                    </div>
                </div>
            )}

            {/* Warning message if all sources are zero */}
            {allSourcesZero && (
                <div className="bg-yellow-50 border-l-4 border-yellow-400 p-4">
                    <div className="flex">
                        <div className="flex-shrink-0">
                            <i className="fas fa-exclamation-triangle text-yellow-400"></i>
                        </div>
                        <div className="ml-3">
                            <p className="text-sm text-yellow-700">
                                All data sources are showing zero records. This might indicate that:
                            </p>
                            <ul className="mt-2 ml-4 list-disc text-sm text-yellow-700">
                                <li>The database tables haven't been populated yet</li>
                                <li>The synchronization process hasn't run</li>
                                <li>There might be an issue with the database connections</li>
                            </ul>
                            <p className="mt-2 text-sm text-yellow-700">
                                Try clicking the "Reload Database" button in the navigation menu to synchronize the data.
                            </p>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
};

export default StatisticsDashboard;