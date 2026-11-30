import { useQuery } from '@tanstack/react-query';
import { AI_SETTINGS_QUERY_KEY, getAiSettings } from '../../api/ai.js';
import ErrorMessage from '../../components/ErrorMessage.jsx';
import Spinner from '../../components/Spinner.jsx';
import AiCatalogSearch from './AiCatalogSearch.jsx';
import AiModelList from './AiModelList.jsx';
import AiUsage from './AiUsage.jsx';
import styles from './AiSettings.module.css';
import settingsStyles from './SettingsPage.module.css';

export default function AiSettings() {
  const { data, error, isPending } = useQuery({
    queryKey: AI_SETTINGS_QUERY_KEY,
    queryFn: ({ signal }) => getAiSettings(signal),
  });

  return (
    <section className={settingsStyles.section} aria-labelledby="ai-heading">
      <h2 id="ai-heading" className={settingsStyles.heading}>
        Inteligência artificial
      </h2>
      {isPending && <Spinner />}
      <ErrorMessage error={error} />
      {data && (
        <>
          <p className={styles.status}>
            {data.configured
              ? 'Chave do provedor configurada.'
              : 'Chave do provedor não configurada. O operador precisa definir QUERYAI_OPENROUTER_API_KEY.'}
          </p>
          {data.dataCollectionAllowed && (
            <p className={styles.warning}>
              A coleta de dados está permitida: o provedor pode guardar o que for enviado e usar em
              treinamento.
            </p>
          )}
          <h3 className={styles.subtitle}>Modelos</h3>
          <AiModelList models={data.models} />
          {data.configured && <AiCatalogSearch listed={data.models} />}
          <AiUsage limits={data.limits} />
        </>
      )}
    </section>
  );
}
