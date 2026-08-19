import axios from 'axios'
import WebApp from '@twa-dev/sdk'

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000'

const client = axios.create({
  baseURL: API_URL,
  headers: { 'Content-Type': 'application/json' }
})

client.interceptors.request.use(config => {
  try {
    const initData = WebApp.initData
    if (initData) {
      config.headers['Telegram-Init-Data'] = initData
    }
  } catch {}
  return config
})

export const marketsApi = {
  getAll: (status) => client.get(status !== undefined ? `/api/markets?status=${status}` : '/api/markets'),
  getById: (id) => client.get(`/api/markets/${id}`),
  getCategories: () => client.get('/api/markets/categories'),
  getAssets: () => client.get('/api/markets/assets'),
  getChart: (id, period) => client.get(`/api/markets/${id}/chart?period=${period}`),
  getPrice: (id) => client.get(`/api/markets/${id}/price`),
  createOracle: (data) => client.post('/api/markets/oracle', data),
  createStructured: (data) => client.post('/api/markets/structured', data)
}

export const ammApi = {
  getPrices: (marketId) => client.get(`/api/amm/prices/${marketId}`),
  buy: (userId, marketId, outcomeId, maxCost) =>
    client.post('/api/amm/buy', { userId, marketId, outcomeId, maxCost }),
  sell: (userId, marketId, outcomeId, shares) =>
    client.post('/api/amm/sell', { userId, marketId, outcomeId, shares })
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
  getUser: (userId) => client.get(`/api/users/${userId}`),
  getBalance: (userId) => client.get(`/api/users/${userId}/balance`),
  getBets: (userId) => client.get(`/api/users/${userId}/bets`),
  getUserMarkets: (userId) => client.get(`/api/users/${userId}/markets`),
  getPositions: (userId) => client.get(`/api/users/${userId}/positions`),
  getTransactions: (userId) => client.get(`/api/users/${userId}/transactions`),
  deposit: (userId, amount) => client.post(`/api/users/${userId}/deposit`, { amount })
}
