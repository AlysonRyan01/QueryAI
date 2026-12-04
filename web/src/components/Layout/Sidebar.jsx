import { NavLink } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { Database, MessageSquare, Settings } from 'lucide-react';
import { getApiVersion } from '../../api/auth.js';
import styles from './Sidebar.module.css';

const NAV_ITEMS = [
  { to: '/chat', label: 'Chat', icon: MessageSquare },
  { to: '/conexoes', label: 'Conexões', icon: Database },
  { to: '/configuracoes', label: 'Configurações', icon: Settings },
];

export default function Sidebar({ open, onNavigate }) {
  const { data: apiVersion } = useQuery({
    queryKey: ['api-version'],
    queryFn: ({ signal }) => getApiVersion(signal),
    staleTime: Infinity,
  });

  return (
    <aside
      id="sidebar"
      className={`${styles.sidebar} ${open ? styles.open : ''}`}
      aria-label="Barra lateral"
    >
      <div className={styles.brand}>
        <img className={styles.logo} src="/favicon.svg" alt="" />
        QueryAI
      </div>
      <nav className={styles.nav} aria-label="Navegação principal">
        {NAV_ITEMS.map(({ to, label, icon: Icon }) => (
          <NavLink
            key={to}
            to={to}
            onClick={onNavigate}
            className={({ isActive }) => `${styles.link} ${isActive ? styles.active : ''}`}
          >
            <Icon size={18} aria-hidden="true" />
            {label}
          </NavLink>
        ))}
      </nav>
      <footer className={styles.footer}>
        <span>Web {import.meta.env.VITE_APP_VERSION}</span>
        <span>API {apiVersion?.version ?? '…'}</span>
      </footer>
    </aside>
  );
}
