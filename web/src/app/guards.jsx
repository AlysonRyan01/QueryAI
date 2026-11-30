import { Navigate, Outlet, useLocation } from 'react-router';
import { useAuth } from './AuthProvider.jsx';
import Spinner from '../components/Spinner.jsx';
import ErrorMessage from '../components/ErrorMessage.jsx';
import styles from './guards.module.css';

export const SETUP_PATH = '/primeiro-acesso';

function FullPageStatus({ children }) {
  return <div className={styles.center}>{children}</div>;
}

export function AuthStatusGate({ children }) {
  const { isLoading, error } = useAuth();

  if (isLoading) {
    return (
      <FullPageStatus>
        <Spinner size={28} />
      </FullPageStatus>
    );
  }

  if (error) {
    return (
      <FullPageStatus>
        <ErrorMessage error={error} />
      </FullPageStatus>
    );
  }

  return children;
}

export function RequireAuth() {
  const { user, accountExists } = useAuth();
  const location = useLocation();

  if (user) return <Outlet />;
  if (accountExists === false) return <Navigate to={SETUP_PATH} replace />;

  const redirect = encodeURIComponent(location.pathname + location.search);
  return <Navigate to={`/login?redirect=${redirect}`} replace />;
}
