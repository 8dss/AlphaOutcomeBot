import axios from 'axios'

const API_URL = import.meta.env.VITE_API_URL || 'https://localhost:7235'

const client = axios.create({
    baseURL: API_URL,
    headers: { 'Content-Type': 'application/json' }
})

export const marketsApi = {
    getAll: (status) => client.get(status !== undefined ? `/api/markets?status=${status}` : '/api/markets'),
    getById: (id) => client.get(`/api/markets/${id}`)
}

export const betsApi = {
    place: (userId, outcomeId, amount) =>
        client.post('/api/bets', { userId, outcomeId, amount }),
    getOdds: (outcomeId) =>
        client.get(`/api/bets/odds/${outcomeId}`),
    getPayout: (outcomeId, amount) =>
        client.get(`/api/bets/payout?outcomeId=${outcomeId}&amount=${amount}`)
}

export const usersApi = {
    getBalance: (userId) => client.get(`/api/users/${userId}/balance`),
    getBets: (userId) => client.get(`/api/users/${userId}/bets`)

    
}
getUserMarkets: (userId) => client.get(`/api/users/${userId}/markets`)
