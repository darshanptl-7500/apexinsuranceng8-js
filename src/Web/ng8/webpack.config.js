'use strict';

/**
 * Webpack 4 build for the Angular 8 hybrid tranche.
 * Outputs a single JIT bundle consumed by ../index.html after AngularJS scripts load.
 *
 * NOTE: Angular JIT + DI requires decorator metadata and must NOT mangle class names.
 * Production minify is disabled for this POC hybrid bundle.
 */
const path = require('path');

module.exports = (env, argv) => {
  const isProd = argv && argv.mode === 'production';

  return {
    mode: isProd ? 'production' : 'development',
    entry: {
      main: path.resolve(__dirname, 'src/main.ts')
    },
    output: {
      path: path.resolve(__dirname, '../scripts/ng8'),
      filename: '[name].js',
      chunkFilename: '[name].chunk.js'
    },
    // Overwrites scripts/ng8/main.js. Restore shim with:
    //   cp scripts/ng8/main.shim.js scripts/ng8/main.js
    resolve: {
      extensions: ['.ts', '.js'],
      modules: [
        path.resolve(__dirname, 'node_modules'),
        path.resolve(__dirname, '../node_modules'),
        'node_modules'
      ]
    },
    module: {
      rules: [
        {
          test: /\.ts$/,
          use: [
            {
              loader: 'ts-loader',
              options: {
                configFile: path.resolve(__dirname, 'tsconfig.app.json'),
                // Must be false so emitDecoratorMetadata produces design:paramtypes for DI
                transpileOnly: false,
                compilerOptions: {
                  emitDecoratorMetadata: true,
                  experimentalDecorators: true
                }
              }
            },
            'angular2-template-loader'
          ]
        },
        {
          test: /\.html$/,
          loader: 'raw-loader',
          options: {
            // Angular JIT expects template: require(...) to be a string, not { default: '...' }
            esModule: false
          }
        },
        {
          test: /\.css$/,
          loader: 'raw-loader',
          options: { esModule: false }
        }
      ]
    },
    externals: {
      angular: 'angular'
    },
    optimization: {
      // JIT DI breaks if constructors / paramtypes are mangled
      minimize: false
    },
    devtool: 'source-map',
    performance: { hints: false },
    stats: 'minimal'
  };
};
