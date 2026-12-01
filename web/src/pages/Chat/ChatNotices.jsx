import styles from './ChatPage.module.css';

export default function ChatNotices({ explanationEnabled, dataCollectionAllowed }) {
  return (
    <div className={styles.notices}>
      <p className={styles.muted}>
        A mensagem, como você escrever, e os nomes das tabelas e colunas liberadas são enviados ao
        OpenRouter e ao provedor do modelo.
      </p>
      {explanationEnabled && (
        <div className={styles.warning}>
          <p>
            Para explicar, até 50 linhas do resultado são enviadas ao OpenRouter e ao provedor do
            modelo.
          </p>
          {dataCollectionAllowed && (
            <p>
              A coleta de dados está permitida: essas linhas podem ser guardadas e usadas em
              treinamento.
            </p>
          )}
        </div>
      )}
    </div>
  );
}
