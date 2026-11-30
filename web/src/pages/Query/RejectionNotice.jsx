import { Link } from 'react-router';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import styles from './QueryPage.module.css';

const STRUCTURE_CODES = new Set([
  'item_blocked',
  'item_not_in_structure',
  'structure_never_read',
  'structure_outdated',
  'structure_changed',
]);

export default function RejectionNotice({ rejection, connectionId }) {
  const userCanWrite = rejection.code === 'user_can_write';

  return (
    <div className={styles.rejection}>
      <ErrorMessage message={rejection.message} />
      {rejection.item && (
        <p>{`${userCanWrite ? 'Permissão encontrada' : 'Item'}: ${rejection.item}`}</p>
      )}
      {userCanWrite && (
        <p>
          Crie no banco um usuário apenas com permissão de leitura e use-o na conexão.{' '}
          <Link to={`/conexoes/${connectionId}/editar`}>Editar a conexão</Link>
        </p>
      )}
      {STRUCTURE_CODES.has(rejection.code) && (
        <p>
          <Link to={`/conexoes/${connectionId}/estrutura`}>Abrir a estrutura</Link>
        </p>
      )}
    </div>
  );
}
