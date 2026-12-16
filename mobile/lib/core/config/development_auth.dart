import '../storage/token_storage.dart';
import 'app_config.dart';

Future<void> initializeDevelopmentAuth(
  AppConfig config,
  TokenStorage storage,
) async {
  if (!config.isDevelopment || config.devJwt.isEmpty) {
    return;
  }

  final existingToken = await storage.readToken();
  if (existingToken == null || existingToken.isEmpty) {
    await storage.saveToken(config.devJwt);
  }
}
