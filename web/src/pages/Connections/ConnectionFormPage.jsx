import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  CONNECTIONS_QUERY_KEY,
  createConnection,
  getConnection,
  testConnectionDraft,
  updateConnection,
} from '../../api/connections.js';
import Button from '../../components/Button.jsx';
import Checkbox from '../../components/Checkbox.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import Input from '../../components/Input.jsx';
import PageHeader from '../../components/PageHeader.jsx';
import Select from '../../components/Select.jsx';
import Spinner from '../../components/Spinner.jsx';
import TextArea from '../../components/TextArea.jsx';
import {
  EMPTY_FORM,
  serverFieldErrors,
  toAccess,
  toConnection,
  toForm,
  validateAccess,
  validateConnection,
} from './connectionForm.js';
import ConnectionGone from './ConnectionGone.jsx';
import { DATABASE_KINDS, findDatabaseKind } from './databaseKinds.js';
import TestResult from './TestResult.jsx';
import styles from './ConnectionFormPage.module.css';

const errorText = (error) =>
  error.code === 'validation_failed' ? 'Revise os campos destacados.' : error.title;

const hasCustomPort = (form) => form.port !== findDatabaseKind(form.kind)?.defaultPort;

function ConnectionForm({ title, description, initialForm, persist }) {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [form, setForm] = useState(initialForm);
  const [portTyped, setPortTyped] = useState(() => hasCustomPort(initialForm));
  const [fieldErrors, setFieldErrors] = useState({});

  const showServerErrors = (error) => setFieldErrors(serverFieldErrors(error));

  const test = useMutation({ mutationFn: testConnectionDraft, onError: showServerErrors });

  const save = useMutation({
    mutationFn: persist,
    onError: showServerErrors,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: CONNECTIONS_QUERY_KEY });
      navigate('/conexoes');
    },
  });

  const change = (changes) => {
    setForm((current) => ({ ...current, ...changes }));
    test.reset();
  };

  const update = (field) => (event) => change({ [field]: event.target.value });

  const updatePort = (event) => {
    setPortTyped(true);
    change({ port: event.target.value });
  };

  const updateKind = (event) => {
    const kind = event.target.value;
    change(portTyped ? { kind } : { kind, port: findDatabaseKind(kind).defaultPort });
  };

  const submit = (validate, mutation, payload) => {
    const errors = validate(form);
    setFieldErrors(errors);
    test.reset();
    save.reset();
    if (Object.keys(errors).length === 0) mutation.mutate(payload(form));
  };

  const handleSave = (event) => {
    event.preventDefault();
    submit(validateConnection, save, toConnection);
  };

  const error = save.error ?? test.error;

  return (
    <>
      <PageHeader title={title} description={description} />
      <form className={styles.form} onSubmit={handleSave} noValidate>
        {error?.status === 404 ? (
          <ConnectionGone error={error} />
        ) : (
          error && <ErrorMessage error={error} message={errorText(error)} />
        )}

        <Input
          label="Nome da conexão"
          name="name"
          autoComplete="off"
          value={form.name}
          onChange={update('name')}
          error={fieldErrors.name}
        />
        <TextArea
          label="Descrição (opcional)"
          name="description"
          value={form.description}
          onChange={update('description')}
          error={fieldErrors.description}
        />
        <Select
          label="Tipo de banco"
          name="kind"
          options={DATABASE_KINDS}
          value={form.kind}
          onChange={updateKind}
          error={fieldErrors.kind}
        />
        <div className={styles.destination}>
          <Input
            label="Endereço"
            name="host"
            autoComplete="off"
            value={form.host}
            onChange={update('host')}
            error={fieldErrors.host}
          />
          <Input
            label="Porta"
            name="port"
            inputMode="numeric"
            autoComplete="off"
            value={form.port}
            onChange={updatePort}
            error={fieldErrors.port}
          />
        </div>
        <Input
          label="Banco de dados"
          name="database"
          autoComplete="off"
          value={form.database}
          onChange={update('database')}
          error={fieldErrors.database}
        />
        <Input
          label="Usuário do banco"
          name="username"
          autoComplete="off"
          value={form.username}
          onChange={update('username')}
          error={fieldErrors.username}
          hint="Use um usuário com permissão somente de leitura."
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
        <Checkbox
          label="Conexão criptografada"
          name="useEncryption"
          checked={form.useEncryption}
          onChange={(event) => change({ useEncryption: event.target.checked })}
          hint="O certificado do servidor não é verificado."
        />

        <TestResult status={test.data?.status} />

        <div className={styles.actions}>
          <Link to="/conexoes" className={styles.cancel}>
            Cancelar
          </Link>
          <Button
            variant="secondary"
            loading={test.isPending}
            disabled={save.isPending}
            onClick={() => submit(validateAccess, test, toAccess)}
          >
            Testar conexão
          </Button>
          <Button type="submit" loading={save.isPending}>
            Salvar
          </Button>
        </div>
      </form>
    </>
  );
}

function NewConnection() {
  return (
    <ConnectionForm
      title="Nova conexão"
      description="Cadastre um banco de dados PostgreSQL ou SQL Server."
      initialForm={EMPTY_FORM}
      persist={createConnection}
    />
  );
}

function ExistingConnection({ id }) {
  const { data, error } = useQuery({
    queryKey: [...CONNECTIONS_QUERY_KEY, id],
    queryFn: ({ signal }) => getConnection(id, signal),
    gcTime: 0,
  });

  if (data) {
    return (
      <ConnectionForm
        title="Editar conexão"
        description="Informe a senha novamente para testar ou salvar."
        initialForm={toForm(data)}
        persist={(connection) => updateConnection(id, connection)}
      />
    );
  }

  if (!error) return <Spinner size={28} />;
  return error.status === 404 ? <ConnectionGone error={error} /> : <ErrorMessage error={error} />;
}

export default function ConnectionFormPage() {
  const { id } = useParams();
  return id ? <ExistingConnection key={id} id={id} /> : <NewConnection key="new" />;
}
