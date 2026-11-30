import { Link } from 'react-router';
import { KeyRound } from 'lucide-react';
import { useAuth } from '../../app/AuthProvider.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import AiSettings from './AiSettings.jsx';
import styles from './SettingsPage.module.css';

export default function SettingsPage() {
  const { user } = useAuth();
  return (
    <>
      <PageHeader title="Configurações" description="Conta e preferências da instância." />
      <section className={styles.section} aria-labelledby="account-heading">
        <h2 id="account-heading" className={styles.heading}>
          Conta
        </h2>
        <dl className={styles.details}>
          <dt>Nome</dt>
          <dd>{user?.name}</dd>
          <dt>E-mail</dt>
          <dd>{user?.email}</dd>
        </dl>
        <Link to="/trocar-senha" className={styles.action}>
          <KeyRound size={16} aria-hidden="true" /> Trocar senha
        </Link>
      </section>
      <AiSettings />
    </>
  );
}
