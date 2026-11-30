import { useState } from 'react';
import { Navigate, useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider.jsx';
import Button from '../../components/Button.jsx';
import Input from '../../components/Input.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import styles from '../Login/LoginPage.module.css';

const MAX_PASSWORD = 128;
const EMAIL_PATTERN = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

const SERVER_FIELDS = {
  name: 'name',
  email: 'email',
  password: 'password',
  passwordConfirmation: 'passwordConfirmation',
};

function validate(form) {
  const errors = {};
  const name = form.name.trim();
  if (name.length < 2 || name.length > 120)
    errors.name = 'O nome deve ter entre 2 e 120 caracteres.';
  if (!EMAIL_PATTERN.test(form.email.trim())) errors.email = 'Informe um e-mail válido.';
  if (!form.password) errors.password = 'Informe a senha.';
  else if (form.password.length > MAX_PASSWORD)
    errors.password = `A senha deve ter no máximo ${MAX_PASSWORD} caracteres.`;
  if (form.passwordConfirmation !== form.password)
    errors.passwordConfirmation = 'A confirmação deve ser igual à senha.';
  return errors;
}

function serverFieldErrors(error) {
  const result = {};
  for (const [field, messages] of Object.entries(error?.errors ?? {})) {
    if (SERVER_FIELDS[field] && messages?.length) result[SERVER_FIELDS[field]] = messages[0];
  }
  return result;
}

export function setupErrorMessage(error) {
  switch (error?.code) {
    case 'rate_limited':
      return 'Muitas tentativas. Aguarde um minuto e tente novamente.';
    case 'https_required':
      return 'Esta instância exige HTTPS. Acesse pelo endereço seguro.';
    case 'validation_failed':
      return 'Revise os campos destacados.';
    default:
      return error?.title ?? 'Não foi possível criar a conta. Tente novamente.';
  }
}

export default function SetupPage() {
  const { user, accountExists, createAccount } = useAuth();
  const navigate = useNavigate();
  const [form, setForm] = useState({ name: '', email: '', password: '', passwordConfirmation: '' });
  const [fieldErrors, setFieldErrors] = useState({});
  const [error, setError] = useState(null);
  const [submitting, setSubmitting] = useState(false);

  if (user) return <Navigate to="/" replace />;
  if (accountExists) return <Navigate to="/login" replace />;

  const update = (field) => (event) => setForm((f) => ({ ...f, [field]: event.target.value }));

  const handleSubmit = async (event) => {
    event.preventDefault();
    const errors = validate(form);
    setFieldErrors(errors);
    setError(null);
    if (Object.keys(errors).length > 0) return;

    setSubmitting(true);
    try {
      await createAccount({ ...form, name: form.name.trim(), email: form.email.trim() });
      navigate('/', { replace: true });
    } catch (err) {
      if (err.code === 'account_already_exists') {
        navigate('/login', { replace: true });
        return;
      }
      setFieldErrors(serverFieldErrors(err));
      setError(err);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className={styles.page}>
      <form className={styles.card} onSubmit={handleSubmit} noValidate>
        <div className={styles.brand}>
          <span className={styles.logo} aria-hidden="true">
            Q
          </span>
          <h1>Criar conta</h1>
        </div>
        <p className={styles.subtitle}>
          Primeiro acesso a esta instância. A conta criada aqui será a única com acesso ao QueryAI.
        </p>

        {error && <ErrorMessage error={error} message={setupErrorMessage(error)} />}

        <Input
          label="Nome"
          name="name"
          autoComplete="name"
          value={form.name}
          onChange={update('name')}
          error={fieldErrors.name}
        />
        <Input
          label="E-mail"
          type="email"
          name="email"
          autoComplete="username"
          value={form.email}
          onChange={update('email')}
          error={fieldErrors.email}
        />
        <Input
          label="Senha"
          type="password"
          name="password"
          autoComplete="new-password"
          value={form.password}
          onChange={update('password')}
          error={fieldErrors.password}
        />
        <Input
          label="Confirmar senha"
          type="password"
          name="passwordConfirmation"
          autoComplete="new-password"
          value={form.passwordConfirmation}
          onChange={update('passwordConfirmation')}
          error={fieldErrors.passwordConfirmation}
        />
        <Button type="submit" loading={submitting}>
          Criar conta e entrar
        </Button>
      </form>
    </div>
  );
}
