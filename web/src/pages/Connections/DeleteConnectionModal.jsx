import { useMutation, useQueryClient } from '@tanstack/react-query';
import { CONNECTIONS_QUERY_KEY, removeConnection } from '../../api/connections.js';
import Button from '../../components/Button.jsx';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import Modal from '../../components/Modal.jsx';

export default function DeleteConnectionModal({ connection, onClose, onGone }) {
  const queryClient = useQueryClient();
  const refreshList = () => queryClient.invalidateQueries({ queryKey: CONNECTIONS_QUERY_KEY });

  const remove = useMutation({
    mutationFn: () => removeConnection(connection.id),
    onSuccess: async () => {
      onClose();
      await refreshList();
    },
    onError: async (error) => {
      if (error.status !== 404) return;
      onGone(error);
      onClose();
      await refreshList();
    },
  });

  return (
    <Modal
      open
      title="Remover conexão"
      onClose={onClose}
      footer={
        <>
          <Button variant="secondary" onClick={onClose}>
            Cancelar
          </Button>
          <Button variant="danger" loading={remove.isPending} onClick={() => remove.mutate()}>
            Remover
          </Button>
        </>
      }
    >
      <p>
        A conexão <strong>{connection.name}</strong> e a senha salva serão apagadas. Esta ação não
        pode ser desfeita.
      </p>
      <ErrorMessage error={remove.error} />
    </Modal>
  );
}
