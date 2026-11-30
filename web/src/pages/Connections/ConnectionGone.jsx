import { Link } from 'react-router';
import ErrorMessage from '../../components/ErrorMessage.jsx';

export default function ConnectionGone({ error }) {
  return (
    <>
      <ErrorMessage error={error} />
      <p>
        <Link to="/conexoes">Voltar para as conexões</Link>
      </p>
    </>
  );
}
