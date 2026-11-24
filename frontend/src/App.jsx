import { Navigate, Route, Routes } from 'react-router-dom'
import Layout from './presentation/views/layout/Layout'
import AdminPage from './presentation/views/pages/AdminPage'
import HistoryPage from './presentation/views/pages/HistoryPage'
import LoginPage from './presentation/views/pages/LoginPage'
import ProfilePage from './presentation/views/pages/ProfilePage'
import SaleDetailPage from './presentation/views/pages/SaleDetailPage'
import SalePage from './presentation/views/pages/SalePage'

export default function App() {
  return (
    <Routes>
      <Route path="login" element={<LoginPage />} />
      <Route element={<Layout />}>
        <Route index element={<SalePage />} />
        <Route path="sales" element={<HistoryPage />} />
        <Route path="sales/:id" element={<SaleDetailPage />} />
        <Route path="profile" element={<ProfilePage />} />
        <Route path="admin" element={<AdminPage />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
