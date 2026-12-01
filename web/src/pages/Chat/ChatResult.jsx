import ErrorMessage from '../../components/ErrorMessage.jsx';
import { failureMessage } from '../Query/executionMessages.js';
import RejectionNotice from '../Query/RejectionNotice.jsx';
import ResultTable from '../Query/ResultTable.jsx';

export default function ChatResult({ result, connectionId }) {
  if (result.status === 'Succeeded') return <ResultTable result={result} />;
  if (result.rejection)
    return <RejectionNotice rejection={result.rejection} connectionId={connectionId} />;
  return <ErrorMessage message={failureMessage(result)} />;
}
