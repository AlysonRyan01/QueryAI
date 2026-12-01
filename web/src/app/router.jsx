import { Outlet } from 'react-router';
import AppLayout from '../components/Layout/AppLayout.jsx';
import ChangePasswordPage from '../pages/ChangePassword/ChangePasswordPage.jsx';
import ChatPage from '../pages/Chat/ChatPage.jsx';
import ConnectionFormPage from '../pages/Connections/ConnectionFormPage.jsx';
import ConnectionsPage from '../pages/Connections/ConnectionsPage.jsx';
import HistoryPage from '../pages/History/HistoryPage.jsx';
import HomePage from '../pages/Home/HomePage.jsx';
import LoginPage from '../pages/Login/LoginPage.jsx';
import NotFoundPage from '../pages/NotFound/NotFoundPage.jsx';
import QueryPage from '../pages/Query/QueryPage.jsx';
import SettingsPage from '../pages/Settings/SettingsPage.jsx';
import SetupPage from '../pages/Setup/SetupPage.jsx';
import StructurePage from '../pages/Structure/StructurePage.jsx';
import { AuthStatusGate, RequireAuth, SETUP_PATH } from './guards.jsx';

export const routes = [
  {
    element: (
      <AuthStatusGate>
        <Outlet />
      </AuthStatusGate>
    ),
    children: [
      { path: SETUP_PATH, element: <SetupPage /> },
      { path: '/login', element: <LoginPage /> },
      {
        element: <RequireAuth />,
        children: [
          { path: '/trocar-senha', element: <ChangePasswordPage /> },
          {
            element: <AppLayout />,
            children: [
              { path: '/', element: <HomePage /> },
              { path: '/conexoes', element: <ConnectionsPage /> },
              { path: '/conexoes/nova', element: <ConnectionFormPage /> },
              { path: '/conexoes/:id/editar', element: <ConnectionFormPage /> },
              { path: '/conexoes/:id/estrutura', element: <StructurePage /> },
              { path: '/conexoes/:id/consulta', element: <QueryPage /> },
              { path: '/chat/:id?', element: <ChatPage /> },
              { path: '/historico', element: <HistoryPage /> },
              { path: '/configuracoes', element: <SettingsPage /> },
              { path: '*', element: <NotFoundPage /> },
            ],
          },
        ],
      },
    ],
  },
];
